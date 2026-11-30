# Agent Discord updates

Agents post meaningful progress, blockers and completion updates to your Discord webhook when it is configured. They attach relevant screenshots already captured for the task. Small tasks do not need extra posts, and a Discord failure does not stop project work.

## Ask an agent

In any WattzUp Codex, Claude Code or Command Code session, ask naturally, for example:

- "Send this update to Discord: the scheduler is ready for review."
- "Send the current Game View screenshot to Discord."
- "Send these images to Discord: `path/to/before.png` and `path/to/after.png`."
- "Pause Discord updates for this task."

Agents follow `AGENTS.md` and the shared `discord-webhook` skill. Explicit requests are sent when the requested content is ready; automatic milestone updates remain enabled unless you ask to pause them. For a newly added or changed skill, reload skills or start a fresh agent session if the running client does not see it yet.

## Setup on Windows

From the project folder, run this in your own terminal:

```powershell
python Tools/AgentDiscord/notify.py --configure
```

Paste the Discord webhook URL at the hidden prompt. Do not paste it into chat or a command line. The tool stores it in your Windows user environment, outside the project; programs running as your Windows user can read it. A running agent can detect the new setting without restarting. Configure each user's machine separately.

Check the setting without posting:

```powershell
python Tools/AgentDiscord/notify.py --status
```

To rotate the webhook, run `--configure` again. To remove it, run `python Tools/AgentDiscord/notify.py --clear`. If the variable was also inherited by a running process, unset `WATTZUP_DISCORD_WEBHOOK_URL` in that process or restart it.

On other systems, set `WATTZUP_DISCORD_WEBHOOK_URL` in the agent's environment. On Windows, the saved user setting takes precedence over the process environment.

### Existing WattzUp VPS configuration

On the WattzUp VPS, the user's private systemd environment file is at `~/.config/environment.d/90-wattzup-discord.conf` (owner-only `0600`, outside the repo). **Do not print, copy, paste or commit the webhook URL.** Agent command shells may not inherit `environment.d` variables, so `notify.py` reads this exact user-owned, private file as a fallback on Linux; process environment variables take precedence. The file is parsed as data, never executed. `python Tools/AgentDiscord/notify.py --status` should report `configured` even in a shell without an inherited variable. Other agents can find the machine-specific instructions at `~/.config/wattzup-agent/discord-notifications.md`.

### Targeted member mentions

The public WattzUp Discord name/username/ID mapping is checked in as [`members.json`](members.json). The webhook URL stays private and is **never** included in the mapping. You can ping a person by either team name or their Discord username:

| Team member | Discord username | User ID |
| --- | --- | --- |
| Andrew | `aranx` | `757234395546648617` |
| Jeff | `Jep` | `1401545367467589683` |
| Kyle | `Kyle` | `890930690340823100` |
| Wilbert | `Zenvi` | `659589037644054528` |

`--mention-member` resolves case-insensitive names and usernames to Discord IDs. Repeat it to ping multiple people. For an intentional recipient outside the team mapping, `--mention-user USER_ID` remains available. Discord receives `<@USER_ID>` and an allowlist containing **only** those users. Ordinary updates send no mentions. Do not use `@everyone`, role pings, or guessed IDs.

```bash
python3 Tools/AgentDiscord/notify.py --message '**Review needed**

Please verify the relationship dialogue in Unity.' --mention-member Kyle
```

Do not ping people merely to test notifications; the local unit tests cover mention formatting and recipient allowlisting.

### Message style

Use a short bold headline, two or three brief bullets, and a compact status/next-step line. Prefer 40–80 words; include changeset IDs and verification limits when relevant. **Separate the headline, sections and final status with one blank line**, especially for mobile Discord. Use real newlines rather than literal `\n`; the sender can normalize escaped-only input for compatibility. In Bash, single-quote a multiline Markdown message containing backticks, so the shell does not execute them as commands.

```text
**WattzUp · A017 — Act transitions**

✅ **Pushed:** `cs172` (`/main`)

- Acts I–II share one completion card.
- Act III keeps its distinct finale.

🧪 **Pending:** Unity visual check; A017 is still open.
```


## Manual examples

```powershell
python Tools/AgentDiscord/notify.py --message "Scheduler layout is ready for review."
python Tools/AgentDiscord/notify.py --message "Current Game View" --image "C:/path/to/capture.png"
python Tools/AgentDiscord/notify.py --message "Before and after" --image "C:/path/to/before.png" --image "C:/path/to/after.png"
```

Messages disable Discord mentions and require a server confirmation. A failed or timed-out request is not retried automatically: check the channel before trying again. For forum or media channels, configure a webhook URL containing `thread_id` for the target thread.
