# Changelog

## Unreleased

- Unity Editor package: loads a saved Profiler capture, finds frames over a target budget, ranks markers by self time, groups GC allocations by the sample that made them, and tags known causes. Window under Window > Analysis > HitchHunt, and a batch mode entry point.
- JSON report for the agent skill.
- Agent skill (SKILL.md) with the spike-cause catalog and the LudoGrade findings format.
- Claude Code plugin wrapper with the /hitchhunt command.
- Planted Spikes sample: a scene that plants one known spike per cause, and an evaluator that scores a capture against them.
- First eval on Unity 6000.3.9f1: 11 of 11 planted spikes detected. Leaves the Editor's own work (EditorLoop) out of frame times by default, skips the Profiler's own overhead markers, and adds marker names seen in the eval (CanvasUpdate.*, File.Read) and a job-wait cause.
- Planted Spikes eval: 24 of 24 planted spikes detected, 0 false alarms.
- First skill eval: a fresh agent traced all 9 root causes in the Planted Spikes capture to the right file and line. Fixes from that run:
  - Markers that are not script methods are now `unknown`, not `script`. PhysX (`Px*`, `PhysX.*`), `GameObject.ActivateAwakeRecursively`, `GameObject.Deactivate`, `CanvasRenderer.Sync*`, `File.Open` and `ReadObjectFromSerializedFile` map to their causes.
  - Offenders only count frames where the marker costs at least 0.5 ms.
  - Skill: severity ranks by repeat and size, a defined impact sort, startup frames at info, confidence no longer capped by Play mode captures, a fallback for inherited methods without a scene, `path:line` locations, and the JSON file shape.
- Second skill eval: all 8 planted causes traced to file and line at high confidence. Skill: startup defined as the frames before the first one in budget, side effects folded into the finding that caused them, gc-alloc severity from the allocating sample, and links by exact numbers count as high confidence.
