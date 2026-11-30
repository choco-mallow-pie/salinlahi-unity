# Salinlahi shared agent skill library

22 active skills are canonical under .agents/skills, mirrored under .claude/skills and .commandcode/skills. Upstream attribution and original resources remain in the pinned lock and UPSTREAM files.

Use python3 Tools/AgentSkills/manage.py --sync, then --check and --self-check. No global skill paths are modified.

Discord milestones and screenshot notifications are handled by the ACTIVE discord-webhook skill and Tools/AgentDiscord/notify.py, with the currently connected private webhook. Inactive WattzUp-only skills are stored under Tools/WattzUpLegacySkills without imported game assets, credentials or UVCS metadata. Read project AGENTS.md before applying any inherited example.

The active safe-merge skill adapts WattzUp merge safety for Git; its original UVCS-only skill is archived but not active.
