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

$markerDir = Join-Path $env:TEMP "ct_playtest_backup"
$marker = Join-Path $markerDir "latest.json"
if (Test-Path $marker) {
    Write-Output "[ERROR] A previous test was not cleaned up ($marker exists). Run end.ps1 first."
    exit 4
}

# --- 1. one call (12-04: each call to the Editor costs about 1.1 s; this used to be 6 calls):
#     not playing? / persistentDataPath / the scene open now / open the test scene / remove stray cameras / Play Unfocused
#     A leftover temporary capture camera would cover the Main Camera (player looks missing, nothing moves).
$code = @"
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
if (EditorApplication.isPlaying) return "PLAYING";
string orig = SceneManager.GetActiveScene().path;
string open = "-";
string want = "$Scene";
if (want != "") {
    bool dirty = false;
    for (int i = 0; i < SceneManager.sceneCount; i++) { if (SceneManager.GetSceneAt(i).isDirty) dirty = true; }
    if (dirty) return "DIRTY";
    string path = null;
    foreach (var g in AssetDatabase.FindAssets("t:Scene " + want)) {
        var p = AssetDatabase.GUIDToAssetPath(g);
        if (System.IO.Path.GetFileNameWithoutExtension(p) == want) { path = p; break; }
    }
    if (path == null) return "NOTFOUND";
    if (SceneManager.GetActiveScene().path != path) EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    open = path;
}
var cams = new System.Text.StringBuilder();
foreach (var c in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Camera>()) {
  if (c == null || EditorUtility.IsPersistent(c)) continue;
  if ((c.gameObject.hideFlags & UnityEngine.HideFlags.DontSave) == 0) continue;
  if (c.name == "SceneCamera" || c.name == "Preview Camera" || !c.enabled) continue;
  cams.Append(c.name).Append(c.name.StartsWith("tmp") ? " (removed) " : " ");
  if (c.name.StartsWith("tmp")) UnityEngine.Object.DestroyImmediate(c.gameObject);
}
string pf = PlayFocusSwitch.SetUnfocused();
return "OK\n" + UnityEngine.Application.persistentDataPath + "\n" + orig + "\n" + open + "\n" + cams + "\n" + pf;
"@
$r = Invoke-UnityEval -Code $code -Timeout 60
if ($r -eq "PLAYING") { Write-Output "[ERROR] The Editor is already in play mode (maybe the user is testing). Stop and ask the user."; exit 3 }
if ($r -eq "DIRTY") { Write-Output "[ERROR] An open scene has unsaved changes. Ask the user before switching scenes."; exit 6 }
if ($r -eq "NOTFOUND") { Write-Output "[ERROR] Scene '$Scene' not found."; exit 6 }
if (-not $r -or -not "$r".StartsWith("OK")) { Write-Output "[ERROR] could not prepare: $r"; exit 5 }
$part = "$r" -split "`n"
$pdp = $part[1] -replace "/", "\"
$origScene = $part[2]
if ($Scene) { Write-Output ("open scene: " + $part[3]); Restore-Foreground 2 }
if ($part[4].Trim()) { Write-Output ("[WARN] hidden camera: " + $part[4]) }
if ($part.Count -gt 5 -and $part[5]) { Write-Output $part[5] }

# --- 2. back up saves (before play: arriving in a scene autosaves)
$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
$backup = Join-Path $markerDir $stamp
New-Item -ItemType Directory -Force $backup | Out-Null
$saves = @(Get-ChildItem -Path $pdp -Filter "save*.json" -ErrorAction SilentlyContinue)
foreach ($f in $saves) { Copy-Item $f.FullName $backup }
Write-Output ("backed up {0} save file(s) from {1} to {2}" -f $saves.Count, $pdp, $backup)

# TMP font assets (dynamic atlas) are rewritten while playing; end.ps1 puts them back byte for byte if they changed.
$fontBackup = Join-Path $backup "fonts"
Write-Output ("backed up {0} font asset(s)" -f (Backup-FontAssets $fontBackup))

$info = [ordered]@{ pdp = $pdp; backup = $backup; scene = $origScene; started = $stamp; fonts = $fontBackup }
($info | ConvertTo-Json) | Set-Content -Path $marker -Encoding UTF8

# --- 3. play
unity command editor.playmode set_run_in_background --enabled true --result-only 2>$null | Out-Null
unity command editor.playmode start --result-only 2>$null | Out-Null

# Pressing play after a script change recompiles first (can take a minute), so wait up to 2 minutes.
# When playing: Play Maximized size (baselines in Tests/Baselines), invincible, and the scene name, in the same call.
$inv = if ($NoInvincible) { "false" } else { "true" }
$ok = $false; $active = ""
for ($i = 0; $i -lt 120; $i++) {
    Start-Sleep -Milliseconds 400
    $p = Invoke-UnityEval -Quiet -Code "if (!UnityEditor.EditorApplication.isPlaying || UnityEditor.EditorApplication.isCompiling) return `"no`"; var m = PlayFocusSwitch.MaximizeIfWas(); if ($inv) Health.PlayerInvincible = true; return `"yes|`" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + `"|`" + Health.PlayerInvincible + `"|`" + m;"
    if ("$p".StartsWith("yes|")) { $ok = $true; $active = "$p"; break }
}
if (-not $ok) { Write-Output "[ERROR] play mode did not start within 2 minutes. Run end.ps1."; exit 7 }
$a = $active -split "\|"
if ($a.Count -gt 3 -and $a[3]) { Write-Output $a[3] }
# give the front back to the window the user was using (only if it was not Unity). Alt tap = Windows lets this process change the foreground.
Restore-Foreground 12
Write-Output ("PlayerInvincible = " + $a[2])
Write-Output ("[RESULT] playing. active scene: " + $a[1])
exit 0
