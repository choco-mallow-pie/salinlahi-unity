---
name: discord-webhook
description: "Send Salinlahi Unity major milestones and screenshots to the existing connected Discord webhook. Use for explicit Discord posting requests, substantive implementation milestones, major visual UI/scene updates, blockers and final verified results."
---

# Salinlahi Discord milestone updates

The user explicitly authorized posting major Salinlahi progress updates to the connected Discord. For substantial completed milestones, meaningful blockers and verified completion, use the existing private webhook through Tools/AgentDiscord/notify.py. Prioritize screenshots for visual milestones such as scene construction, character hands, lighting changes, UI, props or gameplay interactions.

## Safeguards

- Send only actual confirmed status, never speculative claims. Do not post every agent action or tiny edit; avoid duplicate messages across agents.
- For visual changes, capture a fresh game view (including overlay UI) through the authorized Unity Editor using the project-local Unity access queue. Attach a screenshot or labeled contact sheet. Do not substitute source artwork, an older image or a camera-only frame as current gameplay.
- When no current screenshot exists, report that screenshots are pending a working Unity Editor rather than faking one.
- Use the connected private Discord webhook already configured on the VPS. Do not print, copy, commit, expose or ask for its URL. The Python notifier currently falls back to the private WattzUp Discord credential file if no separate Salinlahi webhook has been configured. Thus updates are sent to that existing connected channel, not a newly invented channel.
- Check status with python3 Tools/AgentDiscord/notify.py --status. If the configured webhook is unavailable, keep working and mention the delivery blocker in your report.
- No routine pings, @everyone or role mentions. Do not automatically ping WattzUp team members even if the legacy mapping file is present. Ping a specific person only if requested.
- Do not upload secret material, environment files, contact identifiers, private saves, access tokens, unpublished user data or code files accidentally included in screenshots.

## Message format

Use one bold headline, one blank line, 2–3 short bullets, then one brief status/next-step line. Prefer 40–90 words and under 600 characters with real newlines. Include Git short hash only when relevant, and distinguish source checkout, Editor import, verified compile, tests, gameplay captures and Windows builds.

Examples of local sender usage:

    python3 Tools/AgentDiscord/notify.py --status
    python3 Tools/AgentDiscord/notify.py --message 'Salinlahi Unity project registered; Editor import pending.'
    python3 Tools/AgentDiscord/notify.py --message 'Salinlahi scene visual review' --image 'QA/current-gameview.png'

The sender supports multiple --image values (up to 10). If a user asks for every distinct screen of a feature, include one representative state for each; otherwise, send one or two clear current screenshots with the milestone. Always check that files exist and show the reported changes. See Tools/AgentDiscord/README.md for original implementation details; use this adapted entrypoint for Salinlahi-specific policy.
