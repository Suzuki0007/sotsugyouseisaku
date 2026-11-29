# Prepare and start a play-mode test.
#  1. back up persistentDataPath/save*.json (the user's slots 1-3)
#  2. optionally open a scene (refuses if any open scene has unsaved changes)
#  3. run_in_background on, enter play mode, Health.PlayerInvincible = true
# Always run end.ps1 afterwards, even if the test failed.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/unity-playtest/scripts/start.ps1 [-Scene Stage1_1] [-NoInvincible]
# ASCII only.
param(
    [string]$Scene,
    [switch]$NoInvincible
)

. (Join-Path $PSScriptRoot "..\..\unity-check\scripts\lib.ps1")

# Opening a scene / entering play mode activates the Unity window (Unity itself). Remember the window in front now and give it back after play starts.
if (-not ("CtForeground" -as [type])) {
    Add-Type @"
using System; using System.Runtime.InteropServices;
public class CtForeground {
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
}
"@
}
$prevWindow = [CtForeground]::GetForegroundWindow()
$prevPid = 0; [void][CtForeground]::GetWindowThreadProcessId($prevWindow, [ref]$prevPid)
$prevIsUnity = ((Get-Process -Id $prevPid -ErrorAction SilentlyContinue).ProcessName -eq "Unity")
function Restore-Foreground([int]$Tries = 4) {
    if ($prevIsUnity -or $prevWindow -eq [IntPtr]::Zero) { return }
    for ($k = 0; $k -lt $Tries; $k++) {
        if ([CtForeground]::GetForegroundWindow() -ne $prevWindow) {
            [CtForeground]::keybd_event(0x12, 0, 0, [UIntPtr]::Zero); [CtForeground]::keybd_event(0x12, 0, 2, [UIntPtr]::Zero)
            [void][CtForeground]::SetForegroundWindow($prevWindow)
        }
        Start-Sleep -Milliseconds 400
    }
}
if (-not (Wait-UnityReady)) { exit 2 }

$playing = Invoke-UnityEval -Code "UnityEditor.EditorApplication.isPlaying"
if ($playing -eq $true) {
    Write-Output "[ERROR] The Editor is already in play mode (maybe the user is testing). Stop and ask the user."
    exit 3
}

$markerDir = Join-Path $env:TEMP "ct_playtest_backup"
$marker = Join-Path $markerDir "latest.json"
if (Test-Path $marker) {
    Write-Output "[ERROR] A previous test was not cleaned up ($marker exists). Run end.ps1 first."
    exit 4
}

# --- 1. back up saves
$pdp = Invoke-UnityEval -Code "UnityEngine.Application.persistentDataPath"
if (-not $pdp) { Write-Output "[ERROR] could not read persistentDataPath"; exit 5 }
$pdp = $pdp -replace "/", "\"
$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
$backup = Join-Path $markerDir $stamp
New-Item -ItemType Directory -Force $backup | Out-Null
$saves = @(Get-ChildItem -Path $pdp -Filter "save*.json" -ErrorAction SilentlyContinue)
foreach ($f in $saves) { Copy-Item $f.FullName $backup }
Write-Output ("backed up {0} save file(s) from {1} to {2}" -f $saves.Count, $pdp, $backup)

# TMP font assets (dynamic atlas) are rewritten while playing; end.ps1 puts them back byte for byte if they changed.
$fontBackup = Join-Path $backup "fonts"
Write-Output ("backed up {0} font asset(s)" -f (Backup-FontAssets $fontBackup))

$origScene = Invoke-UnityEval -Code "UnityEngine.SceneManagement.SceneManager.GetActiveScene().path"

$info = [ordered]@{ pdp = $pdp; backup = $backup; scene = $origScene; started = $stamp; fonts = $fontBackup }
($info | ConvertTo-Json) | Set-Content -Path $marker -Encoding UTF8

# --- 2. open scene
if ($Scene) {
    $code = @"
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
string r;
bool dirty = false;
for (int i = 0; i < SceneManager.sceneCount; i++) { if (SceneManager.GetSceneAt(i).isDirty) dirty = true; }
if (dirty) { r = "DIRTY"; }
else {
    string path = null;
    foreach (var g in AssetDatabase.FindAssets("t:Scene $Scene")) {
        var p = AssetDatabase.GUIDToAssetPath(g);
        if (System.IO.Path.GetFileNameWithoutExtension(p) == "$Scene") { path = p; break; }
    }
    if (path == null) { r = "NOTFOUND"; }
    else { EditorSceneManager.OpenScene(path, OpenSceneMode.Single); r = "OK " + path; }
}
r
"@
    $r = Invoke-UnityEval -Code $code -Timeout 60
    Write-Output "open scene: $r"
    if ($r -eq "DIRTY") { Write-Output "[ERROR] An open scene has unsaved changes. Ask the user before switching scenes."; exit 6 }
    if ($r -eq "NOTFOUND") { Write-Output "[ERROR] Scene '$Scene' not found."; exit 6 }
    Restore-Foreground 2
}

# --- 3. play
# a leftover temporary capture camera would cover the Main Camera (player looks missing, nothing moves)
foreach ($s in (Find-StrayCameras -Remove)) { Write-Output "[WARN] hidden camera: $s" }
unity command editor.playmode set_run_in_background --enabled true --result-only 2>$null | Out-Null
# do not bring the Unity window to the front while the user works elsewhere (Game view "Play Unfocused"; end.ps1 restores it)
$pf = Invoke-UnityEval -Quiet -Code "return PlayFocusSwitch.SetUnfocused();"
if ($pf) { Write-Output $pf }
unity command editor.playmode start --result-only 2>$null | Out-Null

$ok = $false
# Pressing play after a script change recompiles first (can take a minute), so wait up to 2 minutes.
for ($i = 0; $i -lt 240; $i++) {
    Start-Sleep -Milliseconds 500
    $p = Invoke-UnityEval -Quiet -Code "UnityEditor.EditorApplication.isPlaying && !UnityEditor.EditorApplication.isCompiling"
    if ($p -eq $true) { $ok = $true; break }
}
if (-not $ok) { Write-Output "[ERROR] play mode did not start within 2 minutes. Run end.ps1."; exit 7 }
# keep the capture size the same as "Play Maximized" (baselines in Tests/Baselines) without taking the focus
$pf = Invoke-UnityEval -Quiet -Code "return PlayFocusSwitch.MaximizeIfWas();"
if ($pf) { Write-Output $pf }
# give the front back to the window the user was using (only if it was not Unity). Alt tap = Windows lets this process change the foreground.
Restore-Foreground 12

if (-not $NoInvincible) {
    Start-Sleep -Milliseconds 500
    $r = Invoke-UnityEval -Code "Health.PlayerInvincible = true; Health.PlayerInvincible"
    Write-Output "PlayerInvincible = $r"
}
$active = Invoke-UnityEval -Code "UnityEngine.SceneManagement.SceneManager.GetActiveScene().name"
Write-Output "[RESULT] playing. active scene: $active"
exit 0
