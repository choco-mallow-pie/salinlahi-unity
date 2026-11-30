---
name: initialize-ai-navigation
description: "Inspect or fix Unity NavMesh surfaces, agents, obstacles, links and appliance walk-up targets. Use for pathfinding setup, stalled agents, invalid paths or avoidance bugs."
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Unity navigation

Read `unity-workflow-router` and inspect existing components before proposing setup. Use CodeGraph for scripts and the selected Editor route for live navigation state.

- Check the installed `com.unity.ai.navigation` version and existing agent types/surfaces. Do not install or upgrade a package just because an upstream recipe starts with installation.
- Trace who computes and updates the destination. Validate surface/agent type, agent placement on the NavMesh, area masks, path status and reachability.
- For WattzUp appliances, compute a walk-up point outside the live collider footprint, then sample the NavMesh. Placement markers identify footprints, not standing destinations.
- Preserve NavMeshAgent baseOffset and rig pivot height when staging or warping characters. Inspect Rigidbody/Animator ownership before changing movement.
- Bake or mutate only what the task requires through Editor APIs. Verify a complete valid path, actual arrival and interaction, plus a relevant obstructed/failure case.

Consult [the navigation reference](references/navigation-system.md) for the matching symptom. [Upstream routing](UPSTREAM.md) contains general recipes; infer required dimensions/behavior from the project before asking the user. Respect existing authorization and intentional settings.
