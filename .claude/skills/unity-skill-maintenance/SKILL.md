---
name: unity-skill-maintenance
description: "Maintain Salinlahi's shared Unity agent skills, canonical metadata, provenance, and mirrored Codex/Claude/Command Code discovery. Use for adding, updating, migrating, syncing, or validating skills."
---

# Salinlahi skill maintenance

Canonical skills: .agents/skills. Mirrors: .claude/skills and .commandcode/skills. The former WattzUp skills have been adapted for this Git-based game; original upstream resources and lock provenance remain in Tools/AgentSkills.

Run python3 Tools/AgentSkills/manage.py --sync, then --check and --self-check. Edit canonical skills only. Do not modify any global skill routers: this project's Tools/AgentSkills/skills.lock.json declares no global_router_mirrors.

WattzUp-only UVCS, UI recreation and Ced character-face skills are saved as inactive references under Tools/WattzUpLegacySkills. The Discord webhook skill is active in the canonical set and Tools/AgentDiscord/notify.py is its script; it uses an existing private connected webhook, not a secret copied to the Git repository. No source asset or Unity package should be copied solely to satisfy a borrowed skill's example.

On completion, verify frontmatter, required links and byte parity across all three agent clients. Do not treat a copied skill as evidence of a successful Unity game import.
