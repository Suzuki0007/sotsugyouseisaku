# Run a scene/asset recipe (C#) from .claude/skills/scene-recipe/recipes in the open Unity Editor.
# Usage:
#   run.ps1 -List                        list recipes (with the first comment line)
#   run.ps1 -Recipe stage1_2_door        run recipes/stage1_2_door.cs
#   run.ps1 -Recipe my_recipe -Timeout 180
#   run.ps1 -Recipe a,b,c                one after another, checking the Editor and backing up fonts only once (12-04)
# A recipe that contains the line "// @helpers" gets recipes/_helpers.cs prepended (shared lambdas).
# "// @tiledmap" also prepends recipes/_tiledmap.cs (Tiledmap_Stage S01-S09).
# Refuses while in play mode or when the active scene has unsaved changes (recipes open and save scenes).
# The combined file is written to %TEMP% (outside Assets, so no import is triggered).
# ASCII only.
param(
    [string]$Recipe,
    [switch]$List,
    [int]$Timeout = 120
)

. (Join-Path $PSScriptRoot "..\..\unity-check\scripts\lib.ps1")
$dir = Join-Path $PSScriptRoot "..\recipes"

if ($List -or -not $Recipe) {
    Get-ChildItem $dir -Filter *.cs | Where-Object { $_.Name -notlike "_*" } | ForEach-Object {
        $first = (Get-Content $_.FullName -Encoding utf8 -TotalCount 1)
        Write-Output ("{0,-28} {1}" -f $_.BaseName, $first)
    }
    return
}

$names = @($Recipe -split "," | ForEach-Object { $_.Trim().Replace(".cs", "") } | Where-Object { $_ })
$paths = @()
foreach ($n in $names) {
    $p = Join-Path $dir ($n + ".cs")
    if (-not (Test-Path $p)) { Write-Output "[ERROR] no recipe: $p"; exit 2 }
    $paths += $p
}

$guard = Invoke-UnityEval -Code 'if (UnityEditor.EditorApplication.isPlaying) return "PLAYING"; for (int i = 0; i < UnityEditor.SceneManagement.EditorSceneManager.sceneCount; i++) { var d = UnityEditor.SceneManagement.EditorSceneManager.GetSceneAt(i); if (d.isDirty) return "DIRTY " + d.path; } return "OK " + UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path;'
if ($null -eq $guard) { Write-Output "[ERROR] editor not reachable"; exit 3 }
if ($guard -eq "PLAYING") { Write-Output "[ERROR] stop play mode first (end.ps1)"; exit 4 }
if ($guard.StartsWith("DIRTY")) { Write-Output "[ERROR] the open scene has unsaved changes ($guard). Ask the user before running a recipe."; exit 5 }
Write-Output "open scene before: $guard"

# A recipe that places Japanese text and saves makes the Editor add characters to the TMP font assets (2026-11-28).
$fontBackup = Join-Path $env:TEMP ("ct_recipe_fonts_" + [guid]::NewGuid().ToString("N"))
[void](Backup-FontAssets $fontBackup)
try {
    for ($k = 0; $k -lt $paths.Count; $k++) {
        $path = $paths[$k]
        if ($paths.Count -gt 1) { Write-Output ("=== recipe " + $names[$k]) }
        $body = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8)
        if ($body -match "//\s*@tiledmap") {
            $body = [IO.File]::ReadAllText((Join-Path $dir "_tiledmap.cs"), [Text.Encoding]::UTF8) + "`n" + $body
        }
        if ($body -match "//\s*@helpers") {
            $helpers = [IO.File]::ReadAllText((Join-Path $dir "_helpers.cs"), [Text.Encoding]::UTF8)
            $body = $helpers + "`n" + $body
        }
        $tmp = Join-Path $env:TEMP ("ct_recipe_" + [guid]::NewGuid().ToString("N") + ".cs")
        [IO.File]::WriteAllText($tmp, $body, (New-Object Text.UTF8Encoding($false)))
        $r = Invoke-UnityEval -File $tmp -Timeout $Timeout
        Remove-Item $tmp -Force -ErrorAction SilentlyContinue
        Write-Output $r
        # a recipe that failed (null) stops the rest: later recipes often build on it
        if ($null -eq $r -and $k -lt $paths.Count - 1) { Write-Output ("[ERROR] stopped: " + $names[$k] + " failed; not run: " + (($names[($k + 1)..($names.Count - 1)]) -join ", ")); break }
    }
} finally {
    Write-Output ("font assets: " + (Restore-FontAssets $fontBackup))
    Remove-Item $fontBackup -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Output "[NEXT] check the references the recipe set (flags, dialogues), then run unity-check -SceneCheck."
