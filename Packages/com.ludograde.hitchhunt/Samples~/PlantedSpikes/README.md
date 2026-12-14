# Planted Spikes

A scene that plants one known spike per HitchHunt cause, so you can measure how many HitchHunt finds.

1. Tools > HitchHunt Lab > Build Planted Spikes Scene. It saves `Assets/HitchHuntLab/PlantedSpikes.unity` and writes a 32 MB generated asset for the sync-load spike. Keep `Assets/HitchHuntLab/Resources` out of version control.
2. Open Window > Analysis > Profiler and start recording. For the most realistic numbers, make a Development Build of the scene with Autoconnect Profiler and record that instead.
3. Enter Play mode, or run the build. The director plants each spike once a second, three rounds, and logs when it is done. Save the capture as a `.data` file.
4. Tools > HitchHunt Lab > Evaluate Capture... and pick the file. The Console shows the detection rate per cause, and `HitchHuntReports/` gets the report and the eval JSON.

Every spike emits an empty marker named `HitchHuntLab.Planted.<cause>` in the frame it plants. The evaluator counts a spike as detected when a spike frame within two frames of that marker names the same cause.
