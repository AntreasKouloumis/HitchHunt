---
name: hitchhunt
description: Finds frame spikes (hitches, stutters, frame drops) in Unity Profiler captures and traces each one to the code that caused it, with a sourced fix. Use when a Unity game stutters or misses its frame budget (60, 72, 90 or 120 Hz, including Quest), or when the user shares a Profiler capture (.data) or a HitchHunt report (.hitchhunt.json).
---

# HitchHunt

Find the frames that go over budget in a Unity Profiler capture, explain each spike from its samples, trace it to the project's code, and propose a fix that rests on a source. Report in the LudoGrade findings format.

HitchHunt only reports what the capture shows. Every number in a finding comes from the report or from the project's code, never from estimation.

## What you need

- The project's Unity version (6000.0 or later). Read it from `ProjectSettings/ProjectVersion.txt`.
- The HitchHunt package in the project. If `Packages/manifest.json` has no `com.ludograde.hitchhunt`, ask before adding this line to its `dependencies`:
  `"com.ludograde.hitchhunt": "https://github.com/AntreasKouloumis/HitchHunt.git?path=/Packages/com.ludograde.hitchhunt"`
- A Profiler capture saved as `.data`, or a report the package already wrote (`*.hitchhunt.json`).
- The target refresh rate. Ask if it is not clear. Quest 2 and 3 usually run at 72 or 90 Hz, desktop at 60 Hz or more.

If the user has no capture yet, tell them how to make a useful one:

1. Build a Development Build with Autoconnect Profiler on, and run it on the target device. An Editor capture includes Editor overhead that players never have.
2. Open Window > Analysis > Profiler, connect to the build, and record at least 300 frames of the moment that stutters.
3. To get the code line behind allocations, turn on Call Stacks for GC.Alloc in the Profiler toolbar before recording.
4. Save the capture with the Save button. It writes a `.data` file.

## Step 1: Produce the report

Use an existing `*.hitchhunt.json` if the user gave one. Otherwise run the analysis in one of two ways.

**With the project open in Unity:** ask the user to open Window > Analysis > HitchHunt, pick the capture, set the refresh rate, press Analyze capture, then Export report. The report lands in `HitchHuntReports/` by default.

**With the project closed:** run Unity in batch mode with `scripts/run-hitchhunt.ps1` (Windows) or `scripts/run-hitchhunt.sh` (macOS, Linux). Pass the project path, the capture path and the refresh rate. Batch mode fails while the same project is open in the Editor.

## Step 2: Read the report

The report is JSON with these parts:

- `budgetMs`, `frameCount`, `framesOverBudget` and `stats` (median, p95, p99, worst): how bad it is overall.
- `editorLoopExcluded`: when true (the default), frame times leave out the Editor's own work, which only exists in captures made in Play mode. A Play mode capture is still noisier than a development build: say so when you report from one.
- `offenders`: markers among the top 3 of at least two spike frames. Start here. One fix to a recurring offender clears several hitches.
- `spikes`: the worst frames, worst first. Each has `causes` (known causes with their time and share of the frame), `topMarkers` (by self time, with the hierarchy path where each cost the most) and `gcAllocations` (bytes per allocating sample, with a call stack when one was recorded).

Each cause id maps to an entry in [references/spike-causes.md](references/spike-causes.md). Read the entry for every cause you report: it has the meaning, the fix and the source.

## Step 3: Trace each spike to code

For each offender and each spike frame, worst first:

1. Take the marker with the most self time that is not a cause like `gpu-wait`.
2. If its cause is `script`, read the class and method from the marker name. Unity 6 writes `Assembly.dll!Namespace::Class.Method() [Invoke]`; older versions write `ClassName.Method`. Search the project for `class ClassName` and read that method. The class is the one that declares the method, so an inherited `Update` names the base class: check which subclasses are in the scene. If the name is a custom `ProfilerMarker` string, search for the string.
3. For a built-in cause such as `instantiate-burst` or `ui-rebuild`, the parent in the marker's `path` names the script or system that triggered it. Read that code.
4. For `gcAllocations`, read the method named in `parentPath`. Use the `callstack` when it is present to find the exact line.
5. Find the specific code behind the cost: the loop, the call, the allocation. Quote the file and line in the evidence.

If the code is not in the project (an engine system, a third-party package), say so and give the fix at the level the user controls: settings, how the system is used, or a workaround.

## Step 4: Write the findings

Write one finding per root cause, not one per frame. Merge spikes that share a root cause into a single finding and list the frames in its evidence.

Use the findings format in [references/findings-format.md](references/findings-format.md). HitchHunt ids are `HH-001`, `HH-002` and so on. Severity:

- `critical`: one cause takes at least a full frame budget in a spike on its own, or it is an offender in at least a quarter of all spike frames.
- `major`: one cause takes at least half the frame budget in a spike.
- `minor`: a measurable cost of at least 0.5 ms that stays under half the budget.
- `info`: worth knowing, but not a frame-time problem HitchHunt can fix: `gpu-wait`, or a spike during a loading screen the player does not see.

Confidence:

- `high`: the marker, the code and the cause all agree.
- `medium`: the cause matches but the code needs one check by a person, or the finding comes from a Play mode capture rather than a development build.
- `low`: a lead only, such as a script marker whose method you could not find.

Every finding has evidence taken from the report (frame index, ms, calls, bytes) and from the code (file and line). Use the source of the matching catalog entry. If no catalog entry fits, say so and leave the finding at `low` confidence rather than inventing a source.

## Step 5: Present the result

Open with one line: how many frames went over budget out of how many, and the worst frame time. Then list the findings in the Markdown form of the findings format, sorted by severity, then by time saved.

Offer to apply the fixes. When you change code, change only what the finding names, and ask the user to record a new capture afterwards so the next report shows the new frame times.

## Limits

- HitchHunt reads the main thread only. Render thread and GPU cost show up as `gpu-wait`.
- Allocation call stacks resolve only in the Editor that recorded the capture.
- It analyzes CPU time per frame. It does not judge memory use or load times in general.
