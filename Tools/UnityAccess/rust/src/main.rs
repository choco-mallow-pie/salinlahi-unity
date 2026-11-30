use clap::{Parser, Subcommand};
use rusqlite::{params, Connection, OptionalExtension, TransactionBehavior};
use serde::Serialize;
use serde_json::{json, Value};
use std::error::Error;
use std::fmt::Write as _;
use std::fs;
use std::io;
use std::path::{Path, PathBuf};
use std::time::{Duration, Instant, SystemTime, UNIX_EPOCH};
use uuid::Uuid;

type Result<T> = std::result::Result<T, Box<dyn Error>>;
const WAIT_TTL: f64 = 600.0;

#[derive(Parser)]
#[command(about = "Cooperative FIFO access to one project's Unity Editor")]
struct Cli {
    /// Unity project root; defaults to the project containing the executable or source.
    #[arg(long)]
    project: Option<PathBuf>,
    #[command(subcommand)]
    command: Command,
}

#[derive(Subcommand)]
enum Command {
    Status,
    Request {
        #[arg(long)]
        agent: String,
        #[arg(long)]
        intent: String,
    },
    Acquire {
        #[arg(long)]
        ticket: String,
        #[arg(long, default_value = "0", value_parser = bounded_wait)]
        wait: f64,
    },
    Check {
        #[arg(long)]
        ticket: String,
    },
    Cancel {
        #[arg(long)]
        ticket: String,
    },
    Release {
        #[arg(long)]
        ticket: String,
        #[arg(long)]
        note: String,
    },
    Recover {
        #[arg(long)]
        ticket: String,
        #[arg(long)]
        note: String,
        #[arg(long, required = true)]
        confirm_idle: bool,
    },
}

fn bounded_wait(value: &str) -> std::result::Result<f64, String> {
    let seconds: f64 = value
        .parse()
        .map_err(|_| "Wait must be between 0 and 30 seconds.")?;
    if !seconds.is_finite() || !(0.0..=30.0).contains(&seconds) {
        return Err("Wait must be between 0 and 30 seconds.".into());
    }
    Ok(seconds)
}

fn failure(message: impl Into<String>) -> Box<dyn Error> {
    io::Error::other(message.into()).into()
}

// Match Python json.dumps(ensure_ascii=True), including UTF-16 surrogate pairs.
fn ascii_output(input: &str) -> String {
    let mut output = String::with_capacity(input.len());
    for c in input.chars() {
        if c < '\u{7f}' {
            output.push(c);
        } else {
            for unit in c.encode_utf16(&mut [0; 2]) {
                write!(output, "\\u{unit:04x}").expect("writing to a String cannot fail");
            }
        }
    }
    output
}

fn now() -> Result<f64> {
    Ok(SystemTime::now().duration_since(UNIX_EPOCH)?.as_secs_f64())
}

fn is_project(path: &Path) -> bool {
    path.join("ProjectSettings/ProjectVersion.txt").is_file()
}

fn default_project() -> Result<PathBuf> {
    let executable = std::env::current_exe()?;
    for base in [executable.as_path(), Path::new(env!("CARGO_MANIFEST_DIR"))] {
        if let Some(project) = base.ancestors().find(|path| is_project(path)) {
            return Ok(project.to_path_buf());
        }
    }
    if let Some(project) = std::env::current_dir()?
        .ancestors()
        .find(|path| is_project(path))
    {
        return Ok(project.to_path_buf());
    }
    Err(failure("Cannot locate the Unity project; pass --project."))
}

fn absolute_project(path: &Path) -> Result<PathBuf> {
    let canonical = fs::canonicalize(path)?;
    #[cfg(windows)]
    {
        let value = canonical.to_string_lossy();
        if let Some(rest) = value.strip_prefix(r"\\?\UNC\") {
            return Ok(PathBuf::from(format!(r"\\{rest}")));
        }
        if let Some(rest) = value.strip_prefix(r"\\?\") {
            return Ok(PathBuf::from(rest));
        }
    }
    Ok(canonical)
}

#[derive(Clone, Serialize)]
struct Request {
    sequence: i64,
    ticket: String,
    agent: String,
    intent: String,
    state: String,
    requested_at: f64,
    touched_at: f64,
    expires_at: Option<f64>,
    #[serde(skip_serializing_if = "Option::is_none")]
    position: Option<usize>,
    #[serde(skip_serializing_if = "Option::is_none")]
    seconds_since_check: Option<f64>,
    #[serde(skip_serializing_if = "Option::is_none")]
    needs_attention: Option<bool>,
}

fn snapshot(db: &Connection, ticket: Option<&str>) -> Result<Value> {
    let mut statement = db.prepare(
        "SELECT sequence, ticket, agent, intent, state, requested_at, touched_at, expires_at \
         FROM requests ORDER BY sequence",
    )?;
    let rows = statement.query_map([], |row| {
        Ok(Request {
            sequence: row.get(0)?,
            ticket: row.get(1)?,
            agent: row.get(2)?,
            intent: row.get(3)?,
            state: row.get(4)?,
            requested_at: row.get(5)?,
            touched_at: row.get(6)?,
            expires_at: row.get(7)?,
            position: None,
            seconds_since_check: None,
            needs_attention: None,
        })
    })?;
    let mut owner: Option<Request> = None;
    let mut waiting = Vec::new();
    let mut state = "absent".to_string();
    let current_time = now()?;
    for item in rows {
        let mut row = item?;
        if Some(row.ticket.as_str()) == ticket {
            state.clone_from(&row.state);
        }
        if row.state == "owner" {
            let elapsed = current_time - row.touched_at;
            row.seconds_since_check = Some(((elapsed * 10.0).round_ties_even() / 10.0).max(0.0));
            row.needs_attention = Some(elapsed >= WAIT_TTL);
            owner = Some(row);
        } else {
            row.position = Some(waiting.len() + 1);
            waiting.push(row);
        }
    }
    let handoff: Option<String> = db
        .query_row("SELECT data FROM handoff WHERE id = 1", [], |row| {
            row.get(0)
        })
        .optional()?;
    let handoff: Option<Value> = handoff
        .map(|value| serde_json::from_str(&value))
        .transpose()?;
    let owns_editor = owner
        .as_ref()
        .is_some_and(|row| Some(row.ticket.as_str()) == ticket);
    Ok(json!({
        "ticket": ticket,
        "state": state,
        "owns_editor": owns_editor,
        "yield_requested": owns_editor && !waiting.is_empty(),
        "owner": owner,
        "waiting": waiting,
        "last_handoff": handoff,
    }))
}

fn lookup(db: &Connection, ticket: &str) -> Result<(String, String)> {
    let row = db
        .query_row(
            "SELECT state, agent FROM requests WHERE ticket = ?",
            [ticket],
            |row| Ok((row.get(0)?, row.get(1)?)),
        )
        .optional()?;
    row.ok_or_else(|| {
        failure("Ticket is absent or its waiting intent expired; request a new ticket.")
    })
}

// Use a single immediate transaction for every command, exactly as the Python queue does.
fn transaction(database: &Path, command: &Command) -> Result<Value> {
    fs::create_dir_all(
        database
            .parent()
            .ok_or_else(|| failure("Invalid queue path."))?,
    )?;
    let mut db = Connection::open(database)?;
    db.busy_timeout(Duration::from_secs(10))?;
    let tx = db.transaction_with_behavior(TransactionBehavior::Immediate)?;
    let version: i64 = tx.query_row("PRAGMA user_version", [], |row| row.get(0))?;
    if version != 0 && version != 1 {
        return Err(failure(format!(
            "Unsupported queue schema {version}; do not delete the database."
        )));
    }
    tx.execute_batch(
        "CREATE TABLE IF NOT EXISTS requests (
            sequence INTEGER PRIMARY KEY AUTOINCREMENT,
            ticket TEXT NOT NULL UNIQUE,
            agent TEXT NOT NULL,
            intent TEXT NOT NULL,
            state TEXT NOT NULL CHECK (state IN ('waiting', 'owner')),
            requested_at REAL NOT NULL,
            touched_at REAL NOT NULL,
            expires_at REAL
        );
        CREATE UNIQUE INDEX IF NOT EXISTS one_owner ON requests(state) WHERE state = 'owner';
        CREATE TABLE IF NOT EXISTS handoff (id INTEGER PRIMARY KEY CHECK (id = 1), data TEXT NOT NULL);
        PRAGMA user_version = 1;",
    )?;
    tx.execute(
        "DELETE FROM requests WHERE state = 'waiting' AND expires_at <= ?",
        [now()?],
    )?;

    let ticket = match command {
        Command::Status => None,
        Command::Request { agent, intent } => {
            let agent = agent.trim();
            let intent = intent.trim();
            if agent.is_empty() || intent.is_empty() {
                return Err(failure("Agent and intent must be nonempty."));
            }
            let ticket = Uuid::new_v4().simple().to_string();
            let time = now()?;
            tx.execute(
                "INSERT INTO requests (ticket, agent, intent, state, requested_at, touched_at, expires_at) \
                 VALUES (?, ?, ?, 'waiting', ?, ?, ?)",
                params![ticket, agent, intent, time, time, time + WAIT_TTL],
            )?;
            Some(ticket)
        }
        Command::Acquire { ticket, .. } => {
            let (state, _) = lookup(&tx, ticket)?;
            let time = now()?;
            let expiry = if state == "waiting" {
                Some(time + WAIT_TTL)
            } else {
                None
            };
            tx.execute(
                "UPDATE requests SET touched_at = ?, expires_at = ? WHERE ticket = ?",
                params![time, expiry, ticket],
            )?;
            let first: Option<String> = tx
                .query_row(
                    "SELECT ticket FROM requests ORDER BY sequence LIMIT 1",
                    [],
                    |row| row.get(0),
                )
                .optional()?;
            let owner: Option<String> = tx
                .query_row(
                    "SELECT ticket FROM requests WHERE state = 'owner'",
                    [],
                    |row| row.get(0),
                )
                .optional()?;
            if owner.is_none() && first.as_deref() == Some(ticket.as_str()) {
                tx.execute(
                    "UPDATE requests SET state = 'owner', expires_at = NULL WHERE ticket = ?",
                    [ticket],
                )?;
            }
            Some(ticket.clone())
        }
        Command::Check { ticket } => {
            let (state, _) = lookup(&tx, ticket)?;
            if state != "owner" {
                return Err(failure(
                    "This ticket does not own the Editor. Do not send Unity commands.",
                ));
            }
            tx.execute(
                "UPDATE requests SET touched_at = ? WHERE ticket = ?",
                params![now()?, ticket],
            )?;
            Some(ticket.clone())
        }
        Command::Cancel { ticket } => {
            let state: Option<String> = tx
                .query_row(
                    "SELECT state FROM requests WHERE ticket = ?",
                    [ticket],
                    |row| row.get(0),
                )
                .optional()?;
            if state.as_deref() == Some("owner") {
                return Err(failure(
                    "Owners must release with a handoff note, not cancel.",
                ));
            }
            tx.execute("DELETE FROM requests WHERE ticket = ?", [ticket])?;
            Some(ticket.clone())
        }
        Command::Release { ticket, note } | Command::Recover { ticket, note, .. } => {
            if note.trim().is_empty() {
                return Err(failure("A handoff note is required."));
            }
            let (state, agent) = lookup(&tx, ticket)?;
            if state != "owner" {
                return Err(failure(
                    "This ticket does not own the Editor; use cancel for a waiting intent.",
                ));
            }
            let handoff = json!({"agent": agent, "ticket": ticket, "note": note.trim(),
                                 "released_at": now()?, "recovered": matches!(command, Command::Recover { .. })});
            tx.execute(
                "INSERT OR REPLACE INTO handoff (id, data) VALUES (1, ?)",
                [handoff.to_string()],
            )?;
            tx.execute("DELETE FROM requests WHERE ticket = ?", [ticket])?;
            Some(ticket.clone())
        }
    };
    let result = snapshot(&tx, ticket.as_deref())?;
    tx.commit()?;
    Ok(result)
}

fn run(cli: Cli) -> Result<i32> {
    let project = absolute_project(&cli.project.map_or_else(default_project, Ok)?)?;
    if !is_project(&project) {
        return Err(failure(format!(
            "Not a Unity project: {}",
            project.display()
        )));
    }
    let database = project
        .join("UserSettings")
        .join("AgentUnity")
        .join("queue.sqlite3");
    let deadline = match &cli.command {
        Command::Acquire { wait, .. } => Some(Instant::now() + Duration::from_secs_f64(*wait)),
        _ => None,
    };
    let mut result = loop {
        let result = transaction(&database, &cli.command)?;
        let Some(end) = deadline else { break result };
        if result["owns_editor"] == true || Instant::now() >= end {
            break result;
        }
        std::thread::sleep(
            end.saturating_duration_since(Instant::now())
                .min(Duration::from_secs(1)),
        );
    };
    result["database"] = json!(database.to_string_lossy());
    println!("{}", ascii_output(&serde_json::to_string_pretty(&result)?));
    Ok(
        if matches!(cli.command, Command::Acquire { .. }) && result["owns_editor"] != true {
            2
        } else {
            0
        },
    )
}

fn main() {
    let cli = match Cli::try_parse() {
        Ok(cli) => cli,
        Err(error) => {
            let code = error.exit_code();
            let output = ascii_output(&error.to_string());
            if error.use_stderr() {
                eprint!("{output}");
            } else {
                print!("{output}");
            }
            std::process::exit(code);
        }
    };
    let code = match run(cli) {
        Ok(code) => code,
        Err(error) => {
            eprintln!(
                "{}",
                ascii_output(
                    &json!({"error": error.to_string(), "owns_editor": false}).to_string()
                )
            );
            1
        }
    };
    std::process::exit(code);
}
