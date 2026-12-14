# HitchHunt

Finds frame spikes in Unity Profiler captures and traces them to code.

**Hunt every hitch.** Part of [LudoGrade](https://github.com/AntreasKouloumis/LudoGrade).

## What it does

- Reads saved Profiler captures frame by frame and flags every frame over your budget.
- Walks the sample hierarchy of each spike down to the scripts and markers that caused it.
- Groups repeat offenders, so one fix can clear many hitches.
- Reports each finding with a severity, the evidence, its source and a fix.

## How it works

An agent skill in the open [Agent Skills](https://agentskills.io) format, plus a Unity package. The skill runs in any agent that reads SKILL.md files, including Claude Code, Codex, Cursor and GitHub Copilot. The package works in the Unity Editor without an agent.

## Status

In development.
