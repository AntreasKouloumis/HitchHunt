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
- `offenders`: markers among the top 3 of at least two spike frames, counted only where they cost at least 0.5 ms. Start here. One fix to a recurring offender clears several hitches.
- `spikes`: the worst frames, worst first. Each has `causes` (known causes with their time and share of the frame), `topMarkers` (by self time, with the hierarchy path where each cost the most) and `gcAllocations` (bytes per allocating sample, with a call stack when one was recorded).
- Each marker has a `cause`. Known causes map to the catalog. `script` is a sample of a script method. `unknown` is anything else: an engine marker the catalog does not list, a custom `ProfilerMarker` from the project, or `Unaccounted time between: ...`, which is time the Profiler recorded no sample for.
- The `gc-alloc` cause always shows 0 ms. Allocating costs time inside the sample that allocates, so judge its cost by that sample's self time in `topMarkers`, and its size by `bytes`.

Each cause id maps to an entry in [references/spike-causes.md](references/spike-causes.md). Read the entry for every cause you report: it has the meaning, the fix and the source.

## Step 3: Trace each spike to code

For each offender and each spike frame, worst first:

1. Take the marker with the most self time that is not a cause like `gpu-wait`.
2. If its cause is `script`, read the class and method from the marker name. Unity 6 writes `Assembly.dll!Namespace::Class.Method() [Invoke]`; older versions write `ClassName.Method()`. When the assembly is Unity's own (`UnityEngine.*`, `Unity.*`, `Burst.*`), the method is engine code: name the project code above it in the `path` instead, as for an engine system. Otherwise search the project for `class ClassName` and read that method. The class is the one that declares the method, so an inherited `Update` names the base class: check which subclasses are in the scene. When you cannot check the scene, tell the subclasses apart by what each one does in the frame: the child markers under the shared method (`Instantiate`, `File.Read`, `GC.Collect`), the `GC.Alloc` calls and bytes, matched against each subclass's code. If exactly one subclass fits on numbers that match its code (call counts, sizes, the calls it makes), that is a firm link. If two still fit, name both and use `medium` confidence.
3. For an `unknown` marker, search the project for the marker string first. If it is a custom `ProfilerMarker`, treat it as `script`. Otherwise it is engine work: read its `path` to find the system or script above it that triggered it. Do not trace `Unaccounted time between: ...` to code; report it only when it is large, at `info`.
4. For a built-in cause such as `instantiate-burst` or `ui-rebuild`, the parent in the marker's `path` names the script or system that triggered it. Read that code.
5. For `gcAllocations`, read the method named in `parentPath`. Use the `callstack` when it is present to find the exact line.
6. Find the specific code behind the cost: the loop, the call, the allocation. Quote the file and line in the evidence.

If the code is not in the project (an engine system, a third-party package), say so and give the fix at the level the user controls: settings, how the system is used, or a workaround.

## Step 4: Write the findings

Write one finding per root cause, not one per frame. Merge spikes that share a root cause into a single finding and list the frames in its evidence. Fold side effects into the finding that caused them: engine work the root cause set off in the same frame (activation under `Destroy`, render pipeline bookkeeping after a spawn, `unknown` markers under the same script method) is evidence for that finding, not a finding of its own.

Use the findings format in [references/findings-format.md](references/findings-format.md). HitchHunt ids are `HH-001`, `HH-002` and so on. Put the file and line in `location` as `path:line` or `path:first-last`, then `; frames ` and the frame indices. With no code in the project, `location` is just `Frames ` and the indices. When the catalog entry lists more than one source, use the one whose page covers the fix you give. When you write the findings to a file, write the JSON object with `tool`, `version`, `target` and `findings`, not a bare array.

**Startup frames.** Startup is the frames at the start of the capture before the first frame that fits the budget. Those frames, and frames behind a loading screen, run once while the player waits. Report a cause that only shows up there at `info`, and say how the player would notice it (a slow first frame, a longer load). A cause that also spikes during play is one finding, rated on its play frames, with the startup cost in its evidence.

**Severity**, from the cause's own time in the finding's play frames. For `gc-alloc`, use the self time of the sample that allocates.

- `critical`: at least a full frame budget, in two or more spike frames. The player hits it more than once.
- `major`: at least a full budget once, or at least half the budget in two or more spike frames.
- `minor`: at least 0.5 ms in a spike, below the levels above.
- `info`: startup and loading frames, `gpu-wait`, and `unknown` time you could not tie to code.

**Order.** Within a severity, sort by impact. For each frame of the finding, take the smaller of the cause's ms and the frame's `overBudgetMs`, and add them up: that is the time over budget the fix removes. Give the impact in the evidence.

**Confidence** says whether the finding is right, not how clean the capture is:

- `high`: the marker, the code and the cause all agree, including a link made on numbers that match the code exactly.
- `medium`: one link needs a check by a person, for example two subclasses of a shared method both fit.
- `low`: a lead only, such as a script marker whose method you could not find.

A Play mode capture holds Editor work that players never have. Say so once, in the opening line of the result, not in every finding.

Every finding has evidence taken from the report (frame index, ms, calls, bytes) and from the code (file and line). Use the source of the matching catalog entry. If no catalog entry fits, say so and leave the finding at `low` confidence rather than inventing a source.

## Step 5: Present the result

Open with one line: how many frames went over budget out of how many, the worst frame time (and the worst play frame when the worst is a startup frame), and whether the capture came from Play mode or a development build. Then list the findings in the Markdown form of the findings format, sorted by severity, then by time saved.

Offer to apply the fixes. When you change code, change only what the finding names, and ask the user to record a new capture afterwards so the next report shows the new frame times.

## Limits

- HitchHunt reads the main thread only. Render thread and GPU cost show up as `gpu-wait`.
- Allocation call stacks resolve only in the Editor that recorded the capture.
- It analyzes CPU time per frame. It does not judge memory use or load times in general.
