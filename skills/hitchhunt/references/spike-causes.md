# Spike causes

The causes HitchHunt knows. Each one has the cause id the Unity package writes into its report, the Profiler markers that signal it, what it means, the fix, and the source the rule comes from.

Match markers on the main thread of a development build. A capture made in Play mode also holds the Editor's own work under `EditorLoop`. The package leaves it out of frame times by default, so spikes reflect the game alone.

Marker names marked **confirmed** were checked against the Planted Spikes eval on Unity 6000.3.9f1.

## gc-collect: garbage collection pause

- **Markers:** `GC.Collect`
- **Means:** The garbage collector ran and paused program code until it finished. It runs because managed allocations filled the heap, so the real cause is the allocations that came before.
- **Fix:** Find the allocations (see gc-alloc) and remove them from per-frame code. If the project has Incremental GC turned off, turning it on spreads the work over several frames. If the code calls `System.GC.Collect()` during play, remove the call: it runs a full, blocking collection. Collect only behind a loading screen.
- **Source:** [Unity Manual: Profiler markers reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers), [Unity Manual: Configuring garbage collection](https://docs.unity.com/en-us/engine/current/manual/analysis/performance-memory/managed-memory/disabling-garbage-collection)

## gc-alloc: managed allocations in the frame

- **Markers:** `GC.Alloc` (the report attributes each one to its parent sample)
- **Means:** Managed heap allocations that the garbage collector will have to clean up later. A spike frame that also allocates a lot points to work that creates new objects, strings, lists or closures.
- **Fix:** Reuse buffers and collections instead of creating them per frame, cache results, avoid LINQ, string concatenation and boxing in hot paths, and pool objects with `UnityEngine.Pool`. Turn on allocation call stacks in the Profiler to get the exact line.
- **Source:** [Unity Manual: Pooling and reusing objects](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/performance-memory/managed-memory/optimizing-code-managed-memory/reusable-code), [Unity Manual: Profiler markers reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers)

## instantiate-burst: many objects created or activated at once (confirmed)

- **Markers:** names starting with `Instantiate`, and `GameObject.ActivateAwakeRecursively` (confirmed)
- **Means:** Objects were cloned from prefabs or switched on during gameplay. Instantiating many at once, or one heavy prefab, costs the clone itself plus every `Awake` and `OnEnable` on it. `SetActive(true)` on many objects costs their `Awake` and `OnEnable` the same way.
- **Fix:** Create the objects ahead of time at load and take them from a pool. Spread unavoidable creation and activation over several frames.
- **Source:** [Unity Manual: Pooling and reusing objects](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/performance-memory/managed-memory/optimizing-code-managed-memory/reusable-code)

## destroy-burst: many objects destroyed or deactivated at once (confirmed)

- **Markers:** `GameObject.Deactivate` (confirmed) and names starting with `Destroy`, often under `Update.ScriptRunDelayedDynamicFrameRate`, where Unity runs delayed `Object.Destroy` calls
- **Means:** Objects were destroyed in a burst, which also feeds the garbage collector.
- **Fix:** Return objects to a pool instead of destroying them.
- **Source:** [Unity Manual: Profiler markers reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers), [Unity Manual: Pooling and reusing objects](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/performance-memory/managed-memory/optimizing-code-managed-memory/reusable-code)

## shader-compile: shader variant created on first use

- **Markers:** `Shader.CreateGPUProgram`, `CreateGPUProgram`, `Shader.Parse`
- **Means:** The graphics driver created a shader variant on the GPU the first time something rendered with it. It happens once per variant, typically when a new effect, material or light first appears.
- **Fix:** Prewarm the variants during loading: record them with `GraphicsStateCollection` and warm them up, or use a `ShaderVariantCollection`. Strip variants the game never uses.
- **Source:** [Unity Manual: Prewarm shaders](https://docs.unity3d.com/6000.1/Documentation/Manual/shader-prewarm.html), [Unity Manual: How Unity loads and uses shaders](https://docs.unity3d.com/Manual/shader-loading.html)

## physics: physics simulation or callbacks

- **Markers:** names starting with `Px` or `PhysX.` (PhysX internals, `PxScene.simulate` confirmed), and names starting with `Physics.`, chiefly `Physics.Processing`, `Physics.Simulate`, `Physics.FetchResults`, `Physics.ProcessReports` and its children `Physics.Contacts`, `Physics.TriggerEnterExits`, `Physics.TriggerStays`
- **Means:** `Physics.Processing` is the main thread waiting for the simulation. `Physics.ProcessReports` is your collision and trigger callbacks. A spike can also come from several fixed steps running in one frame to catch up after a slow frame. With Simulation Mode set to Script, the project calls `Physics.Simulate` itself, and each call runs a full step.
- **Fix:** For simulation cost: fewer active rigidbodies and colliders, simpler collider shapes, a tighter collision matrix. For callback cost: move work out of `OnTriggerStay` and `OnCollisionStay`. For catch-up steps: fix the slow frame that caused them, or lower Maximum Allowed Timestep. For script-driven simulation: call `Physics.Simulate` with a fixed step, once per step that is due, and never loop it inside one frame to reach a time target.
- **Source:** [Unity Manual: Profiler markers reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers), [Unity Scripting API: Physics.Simulate](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics/simulate)

## ui-rebuild: Unity UI canvas rebuilt

- **Markers:** `CanvasUpdate.Layout` and `CanvasUpdate.PreRender` (confirmed), `UGUI.Rendering.UpdateBatches` (confirmed), names starting with `CanvasRenderer.Sync` (confirmed), `Canvas.SendWillRenderCanvases`, `Canvas.BuildBatch`, `PostLateUpdate.UpdateRectTransform`
- **Means:** A UI element changed, so its whole canvas rebuilt its geometry and batches. If it shows up every frame, something on that canvas moves or changes every frame.
- **Fix:** Split moving or changing UI into its own small canvas, away from static UI. Avoid animating layout, and disable hidden UI instead of leaving it active.
- **Source:** [Unity Support: Split canvas for dynamic objects](https://support.unity.com/hc/en-us/articles/115000355466-Split-canvas-for-dynamic-objects), [Unity Learn: Optimizing Unity UI](https://learn.unity.com/tutorial/optimizing-unity-ui)

## sync-load: asset loaded on the main thread

- **Markers:** `File.Read`, `File.Open` and `ReadObjectFromSerializedFile` (confirmed), names starting with `Loading.`, `Resources.Load` or `SerializedFile`, and `AssetBundle.asset` or `AssetBundle.allAssets`
- **Means:** An asset was read from storage on the main thread, from a synchronous `Resources`, `SceneManager` or AssetBundle call, or from reading an `AssetBundleRequest` result before it finished.
- **Fix:** Load asynchronously (`LoadAssetAsync`, Addressables) and wait for completion before use, or preload heavy assets during a loading screen.
- **Source:** [Unity Manual: Analyzing Profiler traces](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/performance-profiler-traces), [Unity Manual: Profiler markers reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers)

## upload-buffer-resize: GPU upload buffer resized

- **Markers:** `AsyncUploadManager.AsyncBufferResized`, `AsyncUploadManager.AsyncBufferDelete`
- **Means:** A texture or mesh upload did not fit the async upload buffer, so Unity resized it, which causes a CPU spike.
- **Fix:** Raise Async Upload Buffer Size in Quality Settings to fit the largest asset that streams in.
- **Source:** [Unity Manual: Profiler markers reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers)

## jit: method compiled on first call

- **Markers:** `Mono.JIT`
- **Means:** With the Mono scripting backend, a method compiled the first time it ran. IL2CPP builds do not have this cost. It is heaviest in the first frames of a capture, while the render pipeline and scripts run for the first time: treat those as startup frames.
- **Fix:** Build with IL2CPP, or call the expensive code path once during loading.
- **Source:** [Unity Manual: Profiler markers reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers)

## expensive-api: an API Unity flags as expensive at runtime

- **Markers:** `Animation.DestroyAnimationClip`, `Animation.AddClip`, `Animation.RemoveClip`, `Animation.Clone`, `Animation.Deactivate`, `Rigidbody.SetKinematic`
- **Means:** The animation calls trigger an expensive internal rebuild. `Rigidbody.SetKinematic` recreates a non-convex MeshCollider.
- **Fix:** Do not call these during gameplay. Set up clips at load, and use convex or primitive colliders on rigidbodies that switch kinematic state.
- **Source:** [Unity Manual: Profiler markers reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers)

## gpu-wait: main thread waiting, not working

- **Markers:** `Gfx.WaitForPresentOnGfxThread`, `Gfx.PresentFrame`, `WaitForTargetFPS`, `Gfx.WaitForRenderThread`, and names ending in `.WaitForLastPresent`
- **Means:** The main thread was idle, waiting for the GPU, the render thread or VSync. The cost is not in this thread's samples. `WaitForTargetFPS` on its own is normal frame pacing, not a problem.
- **Fix:** HitchHunt cannot see the cause from CPU samples. Check the GPU module and Render Thread in the Profiler, and the Frame Debugger, for the spike frame. On Quest, check GPU time in OVR Metrics Tool.
- **Source:** [Unity Manual: Profiler markers reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers)

## job-wait: main thread waiting on jobs

- **Markers:** `Semaphore.WaitForSignal`, `JobHandle.Complete`, `WaitForJobGroupID`
- **Means:** The main thread stopped to wait for worker threads, at a sync point on a job. The cost is in the jobs, not in this thread's samples.
- **Fix:** Find which system completes the job early. Schedule jobs sooner and complete them later in the frame, or split the work so the main thread is not waiting on it. Check the worker threads in the Profiler's Timeline view for the spike frame.
- **Source:** [Unity Manual: Profiler markers reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers)

## script: your own code

- **Markers:** samples of script methods, usually under `BehaviourUpdate`, `FixedBehaviourUpdate`, `PreLateUpdate.ScriptRunBehaviourLateUpdate`, `CoroutinesDelayedCalls` or `Update.ScriptRunDelayedTasks`. Unity 6 names them `Assembly.dll!Namespace::Class.Method() [Invoke]` (confirmed), for example `Game.dll!Game.Enemies::EnemySpawner.Update() [Invoke]`. Older versions write `ClassName.Method()`. Custom `ProfilerMarker` strings come out as `unknown`.
- **Means:** Time spent in game scripts. The marker name gives the class and method to open. The class is the one that declares the method: an `Update` inherited from a base class shows the base class, so check its subclasses too.
- **Fix:** Read the method. Look for work that scales with object count, searches (`Find`, `GetComponent`) in loops, and work that could run once and be cached. Add `ProfilerMarker` scopes inside long methods to narrow it down.
- **Source:** [Unity Manual: Profiler markers reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers)

## unknown: not in this catalog

- **Markers:** any marker that is not a known cause and not a script method: engine internals the catalog does not list (render pipeline steps such as `Inl_...` markers, `LargeAllocation.Free`), custom `ProfilerMarker` strings, and `Unaccounted time between: ...`.
- **Means:** The package cannot name the cause from the marker alone. `Unaccounted time between: ...` is time the Profiler recorded no sample for, usually at startup or while the Editor works.
- **Fix:** Search the project for the marker string: a custom `ProfilerMarker` is the project's own code, so treat it as `script`. Otherwise read the marker's `path` to find what triggered it, and look the marker up in the Profiler markers reference. Report what you cannot tie to code at `info` and `low` confidence.
- **Source:** [Unity Manual: Profiler markers reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/markers)
