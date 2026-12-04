# Clean up after a play-mode test started with start.ps1.
#  1. exit play mode, run_in_background off
#  2. restore persistentDataPath/save*.json exactly as backed up (files created by the test are removed)
#  3. delete Assets/__ClaudeTest
#  4. reopen the scene that was open before the test (only if nothing is unsaved)
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/unity-playtest/scripts/end.ps1 [-KeepTestAssets]
# ASCII only.
#   -NoReopen : leave the test scene open (scenario.ps1 when more scenarios follow; the next start opens its own)
param([switch]$KeepTestAssets, [switch]$NoReopen)

. (Join-Path $PSScriptRoot "..\..\unity-check\scripts\lib.ps1")

# Reopening a scene activates the Unity window (Unity itself). Remember the window in front and give it back at the end.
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

# --- 1. stop
# 12-04: ask to stop and check in the same call (each call to the Editor costs about 1.1 s)
$p = Invoke-UnityEval -Quiet -Code "if (UnityEditor.EditorApplication.isPlaying) { UnityEditor.EditorApplication.isPlaying = false; return true; } return UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode;"
for ($i = 0; $i -lt 60 -and $p -ne $false; $i++) {
    Start-Sleep -Milliseconds 400
    $p = Invoke-UnityEval -Quiet -Code "UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode"
}
unity command editor.playmode set_run_in_background --enabled false --result-only 2>$null | Out-Null
Write-Output "play mode stopped, run_in_background restored"

# --- 2. restore saves
$marker = Join-Path $env:TEMP "ct_playtest_backup\latest.json"
if (Test-Path $marker) {
    $info = Get-Content $marker -Raw -Encoding UTF8 | ConvertFrom-Json
    if ((Test-Path $info.backup) -and (Test-Path $info.pdp)) {
        Get-ChildItem -Path $info.pdp -Filter "save*.json" -ErrorAction SilentlyContinue | Remove-Item -Force
        $files = @(Get-ChildItem -Path $info.backup -Filter "save*.json")
        foreach ($f in $files) { Copy-Item $f.FullName $info.pdp -Force }
        Write-Output ("restored {0} save file(s) to {1} (backup kept at {2})" -f $files.Count, $info.pdp, $info.backup)
    } else {
        Write-Output "[WARN] backup or save folder missing; saves NOT restored. Tell the user."
    }
} else {
    Write-Output "[WARN] no marker file; nothing to restore (start.ps1 was not used?)"
}

# --- 2b. font assets (TMP dynamic atlas grows while playing -> the .asset file changes)
if ($info -and $info.fonts) { Write-Output ("font assets: " + (Restore-FontAssets $info.fonts)) }

# --- 3 + 4. Play Unfocused back, test assets, scene back: one call (12-04)
$delete = if ($KeepTestAssets) { "false" } else { "true" }
$scenePath = if ($info -and $info.scene -and -not $NoReopen) { $info.scene } else { "" }
$code = @"
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
var sb = new System.Text.StringBuilder();
string pf = PlayFocusSwitch.Restore();
if (!string.IsNullOrEmpty(pf)) sb.Append(pf).Append("\n");
if ($delete) sb.Append("Assets/__ClaudeTest: ").Append(AssetDatabase.IsValidFolder("Assets/__ClaudeTest") ? (AssetDatabase.DeleteAsset("Assets/__ClaudeTest") ? "deleted" : "delete failed") : "none").Append("\n");
string want = "$scenePath";
if (want == "") sb.Append("scene: left as is (more scenarios follow)");
else {
  var a = SceneManager.GetActiveScene();
  string r;
  if (a.path == want) r = "same";
  else if (a.isDirty) r = "DIRTY (left as is)";
  else { EditorSceneManager.OpenScene(want, OpenSceneMode.Single); r = "reopened"; }
  sb.Append("scene: ").Append(r).Append(" (").Append(want).Append(")");
}
return sb.ToString();
"@
$r = Invoke-UnityEval -Code $code -Timeout 60
if ($r) { $r -split "`n" | ForEach-Object { Write-Output $_ } }

if (Test-Path $marker) { Remove-Item $marker -Force }
Restore-Foreground 8
Write-Output "[RESULT] cleaned up"
exit 0
