<p align="center"><img src=".github/icon.png" width="96" alt="HitchHunt"></p>

# HitchHunt

Finds frame spikes in Unity Profiler captures and traces them to code.

**Hunt every hitch.** Part of [LudoGrade](https://github.com/AntreasKouloumis/LudoGrade).

## What it does

- Reads saved Profiler captures frame by frame and flags every frame over your budget (60, 72, 90 or 120 Hz, or a custom ms budget).
- Walks the sample hierarchy of each spike and names the cause: GC, instantiate and destroy bursts, physics, UI rebuilds, synchronous loads, shader compiles, JIT, job waits, GPU waits or your own scripts.
- Groups repeat offenders, so one fix can clear many hitches.
- Leaves out Editor overhead in Play mode captures, so you see the game's cost, not the Editor's.
- The agent skill turns the report into findings with a severity, the evidence, the script and line, a source and a fix.

## Results

Tested on Unity 6000.3.9f1 with the Planted Spikes sample: 8 kinds of spike, each planted 3 times in a 1,600 frame Play mode capture.

| | |
|---|---|
| Planted spikes detected | **24 of 24** (100%) |
| Correct cause per kind | 8 of 8 kinds, 3 of 3 each |
| False alarms | **0** |
| Other spike frames | 2, both Play mode startup (`Mono.JIT`), correctly classed as JIT |
| Median frame | 1.82 ms (p95 2.46 ms) with Editor overhead excluded |
| Skill eval | A fresh agent with only the skill, the report and the project traced all 8 planted causes to the right file and line, at high confidence, plus the startup JIT as engine code |

Run it yourself: import the sample, build its scene, record, and pick **Tools > HitchHunt Lab > Evaluate Capture...** ([sample guide](Packages/com.ludograde.hitchhunt/Samples~/PlantedSpikes/README.md)).

## Install

**Unity package.** In Unity, open **Window > Package Manager**, click **+ > Install package from git URL...** and paste:

```
https://github.com/AntreasKouloumis/HitchHunt.git?path=/Packages/com.ludograde.hitchhunt
```

Requires Unity 6.0 or newer.

**Agent skill.** The skill is in the open [Agent Skills](https://agentskills.io) format, so it runs in any agent that reads SKILL.md files: Claude Code, Codex, Cursor, GitHub Copilot and others. Copy `skills/hitchhunt` into your agent's skills folder (for Claude Code: `.claude/skills/` in your project), or install it with:

```
npx skills add AntreasKouloumis/HitchHunt
```

## Use

1. Record your game with the Unity Profiler and save the capture (.data). A development build gives the cleanest numbers; Play mode works too.
2. **In Unity:** open **Window > Analysis > HitchHunt**, pick the capture and the target refresh rate, click **Analyze capture**, then **Export report (JSON)**.
3. **With an agent:** ask it to hunt the hitches in your capture, or run `/hitchhunt` in Claude Code. The skill makes the report (from the window or in batch mode with `skills/hitchhunt/scripts/run-hitchhunt.ps1` or `.sh`), reads it, traces each spike into your code and writes the findings in the shared [LudoGrade findings format](https://github.com/AntreasKouloumis/LudoGrade/blob/main/FINDINGS.md).

The package works without an agent. The agent adds the tracing into your code and the fixes.

## Sources

Each cause in [spike-causes.md](skills/hitchhunt/references/spike-causes.md) links to the Unity documentation it rests on, including:

- [Common Profiler markers](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers)
- [Reusable code and managed memory](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/performance-memory/managed-memory/optimizing-code-managed-memory/reusable-code)
- [Shader loading](https://docs.unity3d.com/Manual/shader-loading.html) and [shader prewarming](https://docs.unity3d.com/6000.1/Documentation/Manual/shader-prewarm.html)
- [Optimizing Unity UI](https://learn.unity.com/tutorial/optimizing-unity-ui)

## License

MIT. See [LICENSE](LICENSE).
