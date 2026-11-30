---
name: unity-play-harness
description: "Design or run repeatable Unity gameplay journeys with readiness predicates, read-only state observations, protected saves and nonempty evidence. Use for automated playtesting and regression flows."
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Unity gameplay journeys

Use `unity-workflow-router` and `unity-debug`. Reuse existing game flows, tests and observation APIs before adding a probe framework. Do not copy the full upstream harness into Assets by default.

1. Define a short journey: initial scene/state, real user actions, readiness predicates, bounded unscaled timeouts and observable outcomes.
2. Observe the game's own state. A probe must read, never advance time/state or set a readiness flag to manufacture success. Drive native transitions through the same input/action funnel as gameplay.
3. Record scene, frame, scaled/unscaled time and the relevant state. Fail on empty samples or a readiness timeout, naming what was missing.
4. Use one Editor owner; serialize journeys sharing UI, input, scenes or saves. Restore protected files byte-for-byte, including their initial nonexistence. Keep artifacts outside Assets.
5. Distinguish a fixture, reflection call or forced starting situation from an end-to-end user journey. Human review still owns the feel verdict.

Useful WattzUp journeys: New Game enters Household; direct Household Play starts fresh; B opens shopping; real save/Continue restores submitted scheduler input before gameplay without opening the scheduler; NPC appliance destinations remain outside colliders. Run only journeys relevant to the change.

Read [journey design](reference/journeys.md), [situations and readiness](reference/situations.md), or [probe contracts](reference/probe-contract.md) as needed. Templates/resources are examples requiring CodeGraph inspection and adaptation before integration; no additional gameplay architecture or shipping probes are required by this skill.
