# Findings format

Every LudoGrade audit reports its results in this format, so findings from different tools can be read, sorted and compared the same way.

## Fields

| Field | Type | Meaning |
|---|---|---|
| `id` | string | Tool prefix and a number, unique within one report: `HH-001`, `JP-014`. |
| `tool` | string | The tool that raised it: `HitchHunt`, `JuicePack`, `WaterCrack`, `SteadyHead`. |
| `severity` | string | `critical`, `major`, `minor` or `info`. Each tool's skill defines what each level means for its domain. |
| `issue` | string | One sentence: what is wrong. |
| `evidence` | string | What shows it: a measured number, a file and line, a marker name, a frame index. Never a guess. |
| `location` | string | Where to look: a script path with an optional `:line` or `:first-last`, a scene or prefab path, or a capture frame range. Empty when it does not apply. |
| `source` | object | The rule the finding rests on: `title` and `url` of the documentation, talk or article. |
| `fix` | string | The change to make, specific enough to act on. |
| `confidence` | string | `high` when the evidence alone proves it, `medium` when it needs one check by a person, `low` when it is a lead to investigate. |

Severity, evidence and source are required on every finding. A finding without evidence is not reported.

## JSON

```json
{
  "tool": "HitchHunt",
  "version": "0.1.0",
  "target": "Capture: arena-quest.data, 72 Hz budget (13.89 ms)",
  "findings": [
    {
      "id": "HH-001",
      "tool": "HitchHunt",
      "severity": "major",
      "issue": "Enemies are instantiated in bursts during gameplay, causing a 24 ms frame.",
      "evidence": "Frame 1482: 38.4 ms. Instantiate took 9.2 ms over 48 calls under EnemySpawner.Update.",
      "location": "Assets/Scripts/Enemies/EnemySpawner.cs:42",
      "source": {
        "title": "Unity Manual: Object pooling",
        "url": "https://docs.unity.com/en-us/engine/6000.3/manual/analysis/performance-memory/managed-memory/optimizing-code-managed-memory/reusable-code"
      },
      "fix": "Pre-warm a pool of enemies at level load with UnityEngine.Pool.ObjectPool and take from it instead of calling Instantiate.",
      "confidence": "high"
    }
  ]
}
```

## Markdown

When a report is shown to a person, each finding is one block in this order:

```markdown
### HH-001 · major · high confidence
Enemies are instantiated in bursts during gameplay, causing a 24 ms frame.

- Evidence: Frame 1482: 38.4 ms. Instantiate took 9.2 ms over 48 calls under EnemySpawner.Update.
- Location: Assets/Scripts/Enemies/EnemySpawner.cs:42
- Fix: Pre-warm a pool of enemies at level load with UnityEngine.Pool.ObjectPool and take from it instead of calling Instantiate.
- Source: [Unity Manual: Object pooling](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/performance-memory/managed-memory/optimizing-code-managed-memory/reusable-code)
```

Findings are sorted by severity, then by measured impact, largest first.
