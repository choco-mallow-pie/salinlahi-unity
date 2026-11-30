"""Post an agent update and optional images to the configured Discord webhook."""

import argparse
import getpass
import json
import mimetypes
import os
import re
import shlex
import stat
import secrets
import sys
from pathlib import Path
from urllib import error, parse, request

SETTING = "SALINLAHI_DISCORD_WEBHOOK_URL"
VPS_CONFIG = Path.home() / ".config/salinlahi-agent/discord-webhook.conf"
HOSTS = {"discord.com", "discordapp.com", "canary.discord.com", "ptb.discord.com"}
USER_AGENT = "DiscordBot (https://discord.com, 1.0) Salinlahi-AgentDiscord/1.0"
MEMBERS_FILE = Path(__file__).with_name("members.json")


class NotifyError(Exception):
    pass


def vps_configured_url():
    """Read only this user's private environment.d setting; never execute it or log its value."""
    if os.name == "nt":
        return ""
    try:
        details = VPS_CONFIG.stat()
        # A webhook is a credential: reject files readable by other users.
        if (not stat.S_ISREG(details.st_mode) or details.st_uid != os.getuid()
                or stat.S_IMODE(details.st_mode) & 0o077):
            return ""
        lines = VPS_CONFIG.read_text(encoding="utf-8").splitlines()
    except (OSError, UnicodeError):
        return ""
    for line in lines:
        key, separator, value = line.partition("=")
        if separator and key.strip() == SETTING:
            try:
                tokens = shlex.split(value.strip(), comments=False, posix=True)
            except ValueError:
                return ""
            return tokens[0] if len(tokens) == 1 else ""
    return ""


def configured_url():
    # Windows user setting takes precedence, including over stale inherited values.
    if os.name == "nt":
        import winreg

        try:
            with winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment") as key:
                value, _ = winreg.QueryValueEx(key, SETTING)
                if value:
                    return value
        except FileNotFoundError:
            pass
    # A process setting takes precedence. VPS agent shells need not inherit systemd
    # environment.d: the private per-user file is consulted as a fallback.
    if SETTING in os.environ:
        return os.environ[SETTING]
    return vps_configured_url()


def request_url(url):
    try:
        parts = parse.urlsplit(url.strip())
        valid = (
            parts.scheme == "https"
            and parts.hostname in HOSTS
            and parts.port in (None, 443)
            and not parts.username
            and not parts.password
            and not parts.fragment
            and re.fullmatch(r"/api(?:/v\d+)?/webhooks/\d+/[A-Za-z0-9._-]+/?", parts.path)
        )
    except (AttributeError, ValueError):
        valid = False
    if not valid:
        raise NotifyError("Invalid Discord webhook URL. Configure it again.")
    query = [(key, value) for key, value in parse.parse_qsl(parts.query) if key != "wait"]
    query.append(("wait", "true"))
    return parse.urlunsplit((parts.scheme, parts.netloc, parts.path, parse.urlencode(query), ""))


def resolve_member_ids(names):
    """Resolve exact team names or Discord usernames from the checked-in, public mapping."""
    if not names:
        return []
    try:
        data = json.loads(MEMBERS_FILE.read_text(encoding="utf-8"))
        entries = data["members"]
        known = {}
        for entry in entries:
            member_id = entry["id"]
            if not re.fullmatch(r"[0-9]{17,20}", member_id):
                raise ValueError("invalid Discord member ID")
            for key in (entry["name"], entry["username"]):
                alias = key.strip().casefold()
                if not alias or (alias in known and known[alias] != member_id):
                    raise ValueError("ambiguous Discord member alias")
                known[alias] = member_id
    except (OSError, UnicodeError, ValueError, KeyError, TypeError) as exc:
        raise NotifyError("WattzUp Discord member mapping is missing or invalid.") from None
    result = []
    for name in names:
        member_id = known.get(name.strip().casefold())
        if member_id is None:
            raise NotifyError(f"Unknown WattzUp Discord member: {name}. Use a listed team name or username.")
        result.append(member_id)
    return result


def make_request(url, message, images, mention_user_ids=()):
    # Some callers pass JSON-escaped line breaks through a shell; render them as lines.
    # Leave messages with real newlines unchanged (including literal code snippets).
    if "\n" not in message and "\\n" in message:
        message = message.replace("\\r\\n", "\n").replace("\\n", "\n")
    # Targeted mentions are opt-in; routine posts still suppress every ping.
    users = list(dict.fromkeys(str(value) for value in mention_user_ids))
    if len(users) > 10 or any(not re.fullmatch(r"[0-9]{17,20}", uid) for uid in users):
        raise NotifyError("Mention IDs must be valid numeric Discord user IDs (maximum 10).")
    if users:
        # Allow callers to position an already allowlisted mention naturally in text.
        # Append only IDs not already present in Discord's explicit mention syntax.
        missing = [uid for uid in users if f"<@{uid}>" not in message and f"<@!{uid}>" not in message]
        if missing:
            mentions = "**Notify:** " + " ".join(f"<@{uid}>" for uid in missing)
            message = (message.rstrip() + "\n" if message.strip() else "") + mentions
    if not message.strip() and not images:
        raise NotifyError("Provide a message or at least one image.")
    if len(message) > 2000:
        raise NotifyError("Discord messages must be at most 2000 characters.")
    if len(images) > 10:
        raise NotifyError("Discord accepts at most 10 attachments per message.")
    allowed = {"parse": []}
    if users:
        allowed["users"] = users
    payload = json.dumps({"content": message, "allowed_mentions": allowed}, ensure_ascii=False).encode("utf-8")
    if not images:
        return request.Request(url, payload, {"Content-Type": "application/json", "User-Agent": USER_AGENT}, method="POST")

    boundary = "salinlahi-" + secrets.token_hex(16)
    body = bytearray()

    def part(headers, data):
        body.extend(f"--{boundary}\r\n{headers}\r\n\r\n".encode("ascii"))
        body.extend(data)
        body.extend(b"\r\n")

    part('Content-Disposition: form-data; name="payload_json"\r\nContent-Type: application/json', payload)
    for index, image in enumerate(images):
        path = Path(image)
        try:
            contents = path.read_bytes()
        except OSError:
            raise NotifyError(f"Cannot read image: {path.name}") from None
        name = re.sub(r"[^A-Za-z0-9._-]", "_", path.name)[-120:] or "image"
        name = f"{index + 1}-{name}"
        content_type = mimetypes.guess_type(name)[0] or "application/octet-stream"
        part(
            f'Content-Disposition: form-data; name="files[{index}]"; filename="{name}"\r\n'
            f"Content-Type: {content_type}",
            contents,
        )
    body.extend(f"--{boundary}--\r\n".encode("ascii"))
    return request.Request(url, bytes(body), {"Content-Type": f"multipart/form-data; boundary={boundary}", "User-Agent": USER_AGENT}, method="POST")


class NoRedirect(request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


def send(webhook, message, images, mention_user_ids=()):
    req = make_request(request_url(webhook), message, images, mention_user_ids)
    try:
        with request.build_opener(NoRedirect()).open(req, timeout=30) as response:
            result = json.load(response)
    except error.HTTPError as exc:
        raise NotifyError(f"Discord returned HTTP {exc.code}; the update was not confirmed.") from None
    except (error.URLError, TimeoutError, OSError, ValueError):
        raise NotifyError("Discord delivery was not confirmed. Check Discord before retrying.") from None
    if not isinstance(result, dict) or not result.get("id"):
        raise NotifyError("Discord returned no message confirmation. Check Discord before retrying.")


def configure():
    if os.name != "nt":
        raise NotifyError(f"Set the {SETTING} environment variable before launching the agent.")
    if not sys.stdin.isatty():
        raise NotifyError("Run --configure in an interactive terminal so the webhook can be entered privately.")
    import winreg

    value = getpass.getpass("Paste Discord webhook URL (input is hidden): ").strip()
    request_url(value)
    try:
        with winreg.CreateKeyEx(winreg.HKEY_CURRENT_USER, "Environment", 0, winreg.KEY_SET_VALUE) as key:
            winreg.SetValueEx(key, SETTING, 0, winreg.REG_SZ, value)
    except OSError:
        raise NotifyError("Could not save the Windows user setting.") from None
    print("Webhook configured in the current Windows user environment.")


def clear():
    if os.name != "nt":
        raise NotifyError(f"Unset the {SETTING} environment variable to disable posting.")
    import winreg

    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment", 0, winreg.KEY_SET_VALUE) as key:
            winreg.DeleteValue(key, SETTING)
    except FileNotFoundError:
        pass
    except OSError:
        raise NotifyError("Could not remove the Windows user setting.") from None
    print("Windows user setting removed. Also unset it in any running process that inherited it.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--configure", action="store_true", help="privately save a webhook for this Windows user")
    mode.add_argument("--clear", action="store_true", help="remove the saved Windows user webhook")
    mode.add_argument("--status", action="store_true", help="check configuration without sending")
    parser.add_argument("--message", default="", help="update text, up to 2000 characters")
    parser.add_argument("--image", action="append", default=[], help="image path; repeat for more images")
    parser.add_argument("--mention-user", action="append", default=[], metavar="USER_ID",
                        help="explicitly notify one numeric Discord user ID; repeat for multiple users")
    parser.add_argument("--mention-member", action="append", default=[], metavar="NAME_OR_USERNAME",
                        help="notify a WattzUp member by name or Discord username; repeat as needed")
    args = parser.parse_args()
    try:
        if args.configure:
            configure()
        elif args.clear:
            clear()
        elif args.status:
            url = configured_url()
            if not url:
                print("Discord webhook: not configured")
                return 1
            request_url(url)
            print("Discord webhook: configured")
        else:
            url = configured_url()
            if not url:
                raise NotifyError("Discord webhook is not configured. Run --configure in a terminal.")
            recipients = args.mention_user + resolve_member_ids(args.mention_member)
            send(url, args.message, args.image, recipients)
            print("Discord update confirmed.")
    except NotifyError as exc:
        print(str(exc), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
