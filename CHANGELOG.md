# Changelog

## Unreleased

- Unity Editor package: loads a saved Profiler capture, finds frames over a target budget, ranks markers by self time, groups GC allocations by the sample that made them, and tags known causes. Window under Window > Analysis > HitchHunt, and a batch mode entry point.
- JSON report for the agent skill.
- Agent skill (SKILL.md) with the spike-cause catalog and the LudoGrade findings format.
- Claude Code plugin wrapper with the /hitchhunt command.
- Planted Spikes sample: a scene that plants one known spike per cause, and an evaluator that scores a capture against them.
- First eval on Unity 6000.3.9f1: 11 of 11 planted spikes detected. Leaves the Editor's own work (EditorLoop) out of frame times by default, skips the Profiler's own overhead markers, and adds marker names seen in the eval (CanvasUpdate.*, File.Read) and a job-wait cause.
