---
name: unity-profiling
description: "Measure a demonstrated Unity performance issue using matching before/after runs, valid profiler counters, frame distributions and allocation evidence. Use for hitches, GC, frame cost or runtime leaks."
---


> Salinlahi adaptation: follow AGENTS.md and the project Unity workflow router first. WattzUp paths, gameplay assumptions, UVCS actions, queues, or notification recipients in these imported examples do not apply to this project.
# Unity performance evidence

Name the symptom, reproduction and target budget first. Use the existing Editor route; do not add instrumentation or optimize unrelated systems without a concrete question.

- Discover counters available to the installed Unity version/render pipeline. Distinguish missing counters and flat zero readings from valid measurements.
- Hold scene, seed, resolution, graphics API, quality, vsync, warm-up, input sequence and run mode constant. Editor, headless and player measurements are different instruments.
- Record sample count, median, p95, worst frame and relevant GC/work counters. Repeat noisy windows before attributing a change; do not claim GPU/player performance from Editor frame times.
- Change one cause, repeat the same situation, and report numbers with their scope. Check whether an apparent gain came from skipping required work.
- Other heavy jobs distort results. Defer measurement during imports, reloads or another agent's workload; do not stop the user's processes to obtain a quiet machine.
- Reuse native Profiler/ProfilerRecorder or existing project hooks. Review copied scripts first; keep debug-only instrumentation gated and preserve saves during journeys.

Load [counter discovery](reference/counters.md), [frame windows](reference/frame-windows.md), [comparison](reference/compare.md), or [measurement hygiene](reference/frame-hygiene.md) only as needed. For retained runtime assets use [leak guidance](reference/runtime-asset-leaks.md). Bundled scripts/resources are optional, not an installation step.
