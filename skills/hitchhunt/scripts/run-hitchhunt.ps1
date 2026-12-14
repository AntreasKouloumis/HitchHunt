# Runs HitchHunt on a Profiler capture in Unity batch mode and prints the report path.
# Usage: .\run-hitchhunt.ps1 -Project C:\Path\To\Project -Capture C:\Path\To\capture.data [-Hz 72] [-Out report.json] [-Unity C:\Path\To\Unity.exe]
# Close the project in the Unity Editor first: batch mode cannot open a project that is already open.
param(
    [Parameter(Mandatory = $true)][string]$Project,
    [Parameter(Mandatory = $true)][string]$Capture,
    [int]$Hz = 60,
    [string]$Out = "",
    [string]$Unity = ""
)

$ErrorActionPreference = "Stop"

if ($Unity -eq "") {
    $versionLine = Select-String -Path (Join-Path $Project "ProjectSettings\ProjectVersion.txt") -Pattern "^m_EditorVersion:\s*(.+)$"
    $version = $versionLine.Matches[0].Groups[1].Value.Trim()
    $Unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
}

if (-not (Test-Path $Unity)) { throw "Unity not found at $Unity. Pass -Unity with the path to Unity.exe." }

$arguments = @(
    "-batchmode", "-nographics",
    "-projectPath", $Project,
    "-executeMethod", "LudoGrade.HitchHunt.Editor.HitchHuntRunner.RunFromCommandLine",
    "-hitchhuntCapture", (Resolve-Path $Capture).Path,
    "-hitchhuntHz", $Hz,
    "-logFile", "-"
)
if ($Out -ne "") { $arguments += @("-hitchhuntOut", $Out) }

& $Unity @arguments | Select-String "\[HitchHunt\]"
exit $LASTEXITCODE
