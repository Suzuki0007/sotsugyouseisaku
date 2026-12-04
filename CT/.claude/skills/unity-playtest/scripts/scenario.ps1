# Run a test scenario (Tests/Scenarios/<name>.txt) in play mode and report PASS / FAIL for every "expect" line.
# Usage:
#   scenario.ps1 -Name stage1_2_rescue          (or a full path to a .txt file)
#   scenario.ps1 -Name all                      run every scenario in Tests/Scenarios
#   scenario.ps1 -Name a,b,c                    run these one after another
#   scenario.ps1 -Affected                      run the scenarios that match the changed files (affected.tsv); -WhatIf only lists them
#   options: -KeepPlaying (do not stop play mode at the end), -Legacy (the old one-eval-per-line runner)
#   12-04 (faster checks):
#   -From <mark>   start right after the line "mark <mark>" (state saved there by the last full run; see SKILL.md)
#   -Speed 3       game time x3 (key presses stay real time; "speed 1" in the scenario for a real-time section)
#   -KeepGoing     do not stop at the first failure (default: stop at the first FAIL; KNOWN lines never stop)
#   Tests/known_failures.tsv lists lines that are known to fail: they print KNOWN and do not count.
# How it works (2026-11-28): the first "scene" line starts play mode through start.ps1 (save backup, invincible).
# Every later line goes to the Editor in ONE eval: C# expressions (expect eval / within / wait until / eval) become
# lambdas, and Assets/Script/Debug/Editor/ScenarioRunner.cs runs the steps in EditorApplication.update and appends
# results to a file that this script prints. end.ps1 always runs at the end (restores saves and fonts).
# The command list is the same as scenario_legacy.ps1 (the planner guide is in Docs/).
# ASCII only (scenario files are UTF-8 and may contain Japanese).
param(
    [string]$Name,
    [switch]$Affected,
    [switch]$WhatIf,
    [switch]$KeepPlaying,
    [switch]$StopOnFail,     # kept for old calls (now the default)
    [switch]$KeepGoing,
    [string]$From,
    [double]$Speed = 1,
    [switch]$Legacy,
    # save the "expect looks" screenshots as the new baselines (Tests/Baselines/<name>.png) instead of comparing
    [switch]$UpdateBaselines,
    # internal: more scenarios follow (end.ps1 does not reopen the original scene; the next start opens its own)
    [switch]$Chain
)
$ErrorActionPreference = "Continue"
$ps = "powershell"
$ctRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..\..\..")).Path
$scenarioDir = Join-Path $ctRoot "Tests\Scenarios"
$StopOnFail = -not $KeepGoing

if ($Legacy) {
    $a = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", (Join-Path $PSScriptRoot "scenario_legacy.ps1"), "-Name", $Name)
    if ($KeepPlaying) { $a += "-KeepPlaying" }; if ($StopOnFail) { $a += "-StopOnFail" }
    & $ps @a; exit $LASTEXITCODE
}

if ($Affected) {
    $pick = & $ps -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot "affected.ps1")
    $names = @($pick | Where-Object { $_ -match "^RUN\t" } | ForEach-Object { ($_ -split "`t")[1] })
    $pick | Where-Object { $_ -notmatch "^RUN\t" } | ForEach-Object { Write-Output $_ }
    if ($WhatIf -or $names.Count -eq 0) { if ($names.Count -eq 0) { Write-Output "nothing to run" } else { Write-Output ("would run: " + ($names -join ", ")) }; exit 0 }
    $Name = $names -join ","
}
if (-not $Name) { Write-Output "[ERROR] -Name <scenario>|all|a,b or -Affected"; exit 2 }

# --- several scenarios: run each in its own process (its own play session)
$list = $null
if ($Name -eq "all") { $list = @(Get-ChildItem $scenarioDir -Filter *.txt | Sort-Object Name | ForEach-Object { $_.FullName }) }
elseif ($Name.Contains(",")) { $list = @($Name -split "," | ForEach-Object { $_.Trim() } | Where-Object { $_ }) }
if ($list) {
    $failedFiles = @(); $sw = [Diagnostics.Stopwatch]::StartNew()
    # the scenes in between stay open (-Chain): remember the scene open now and reopen it at the very end
    . (Join-Path $PSScriptRoot "..\..\unity-check\scripts\lib.ps1")
    $origScene = Invoke-UnityEval -Quiet -Code "UnityEngine.SceneManagement.SceneManager.GetActiveScene().path"
    for ($n = 0; $n -lt $list.Count; $n++) {
        $f = $list[$n]
        Write-Output ""
        Write-Output ("=================== " + [IO.Path]::GetFileNameWithoutExtension($f))
        $a = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", $PSCommandPath, "-Name", $f, "-Speed", "$Speed")
        if ($KeepGoing) { $a += "-KeepGoing" }
        if ($UpdateBaselines) { $a += "-UpdateBaselines" }
        $a += "-Chain"
        & $ps @a
        if ($LASTEXITCODE -ne 0) { $failedFiles += [IO.Path]::GetFileNameWithoutExtension($f) }
    }
    if ($origScene) {
        $r = Invoke-UnityEval -Quiet -Code "var a = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (a.path == `"$origScene`") return `"same`"; if (a.isDirty) return `"DIRTY (left as is)`"; UnityEditor.SceneManagement.EditorSceneManager.OpenScene(`"$origScene`", UnityEditor.SceneManagement.OpenSceneMode.Single); return `"reopened`";"
        Write-Output ("scene: {0} ({1})" -f $r, $origScene)
    }
    Write-Output ""
    Write-Output ("ALL: {0} scenario(s) in {1} s, failed: {2}" -f $list.Count, [int]$sw.Elapsed.TotalSeconds, $(if ($failedFiles.Count) { $failedFiles -join ", " } else { "none" }))
    if ($failedFiles.Count) { exit 1 } else { exit 0 }
}

. (Join-Path $PSScriptRoot "..\..\unity-check\scripts\lib.ps1")
$file = if (Test-Path $Name) { $Name } else { Join-Path $scenarioDir ($Name + ".txt") }
if (-not (Test-Path $file)) { Write-Output "[ERROR] no scenario: $file"; exit 2 }
$lines = Get-Content $file -Encoding UTF8
$scenarioName = [IO.Path]::GetFileNameWithoutExtension($file)

function Q([string]$s) { return '@"' + $s.Replace('"', '""') + '"' }

# --- known failures: Tests/known_failures.tsv  (scenario <TAB> the line text as written, without the "  # memo" <TAB> reason)
$known = @{}
$knownFile = Join-Path $ctRoot "Tests\known_failures.tsv"
if (Test-Path $knownFile) {
    foreach ($k in (Get-Content $knownFile -Encoding UTF8)) {
        if (-not $k.Trim() -or $k.StartsWith("#")) { continue }
        $c = $k -split "`t"
        if ($c.Count -ge 2 -and $c[0].Trim() -eq $scenarioName) { $known[$c[1].Trim()] = $true }
    }
}

# --- marks ("mark <name>" lines) for -From and for the rerun hint
$marks = @()
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i].Trim() -match "^mark\s+(\S+)") { $marks += [pscustomobject]@{ no = $i + 1; name = $Matches[1] } }
}
$fromLine = 0
if ($From) {
    $m = $marks | Where-Object { $_.name -eq $From } | Select-Object -First 1
    if (-not $m) { Write-Output ("[ERROR] no line 'mark $From' in $scenarioName (marks: " + (($marks | ForEach-Object { $_.name }) -join ", ") + ")"); exit 2 }
    $markFile = Join-Path $env:TEMP ("ct_scenario_marks\" + $scenarioName + "__" + $From + ".json")
    if (-not (Test-Path $markFile)) { Write-Output "[ERROR] no saved state for mark '$From': run the scenario once without -From"; exit 2 }
    $age = (Get-Date) - (Get-Item $markFile).LastWriteTime
    Write-Output ("   from mark '{0}' (line {1}, state saved {2:N0} min ago; run once without -From if you changed anything before it)" -f $From, $m.no, $age.TotalMinutes)
    $fromLine = $m.no
}

# --- parse: lines before the first "scene" may only be "invincible"; the rest become steps
$invincible = $true; $firstScene = $null; $steps = New-Object System.Collections.ArrayList
if ($From) { [void]$steps.Add(("  new ScenarioRunner.Step(0, {0}, @""resume"", {1})," -f (Q ("resume " + $From)), (Q $markFile))) }
for ($i = 0; $i -lt $lines.Count; $i++) {
    $no = $i + 1
    $raw = $lines[$i]
    $cut = $raw.IndexOf("  #"); if ($cut -ge 0) { $raw = $raw.Substring(0, $cut) }
    $line = $raw.Trim()
    if (-not $line -or $line.StartsWith("#")) { continue }
    $sp = $line.IndexOf(" ")
    $cmd = if ($sp -lt 0) { $line } else { $line.Substring(0, $sp) }
    $arg = if ($sp -lt 0) { "" } else { $line.Substring($sp + 1).Trim() }
    if (-not $firstScene) {
        if ($cmd -eq "invincible") { $invincible = ($arg -ne "off"); continue }
        if ($cmd -eq "scene") { $firstScene = $arg; continue }
        Write-Output "[ERROR] line ${no}: the first command must be 'scene' (or 'invincible')"; exit 2
    }
    if ($no -le $fromLine) { continue }
    $cond = "null"; $eval = "null"
    $p = $arg -split "\s+", 2
    if ($cmd -eq "expect" -and $p[0] -eq "eval") { $cond = "() => (" + $p[1] + ")" }
    elseif ($cmd -eq "expect" -and $p[0] -eq "within") { $q = $p[1] -split "\s+", 2; $cond = "() => (" + $q[1] + ")" }
    elseif ($cmd -eq "wait" -and $p[0] -eq "until") { $q = $p[1] -split "\s+", 2; $cond = "() => (" + $q[1] + ")" }
    elseif ($cmd -eq "eval") {
        if ($arg -match "\breturn\b") { $eval = "() => { " + $arg + " }" }
        elseif ($arg.TrimEnd().EndsWith(";")) { $eval = "() => { " + $arg + " return `"ok`"; }" }
        # a method call may return void (eval SetMood(...)): run it as a statement (its value is not printed)
        elseif ($arg.TrimEnd().EndsWith(")")) { $eval = "() => { " + $arg + "; return `"ok`"; }" }
        else { $eval = "() => (object)(" + $arg + ")" }
    }
    $isKnown = if ($known.ContainsKey($line)) { "true" } else { "false" }
    [void]$steps.Add(("  new ScenarioRunner.Step({0}, {1}, {2}, {3}, {4}, {5}, {6})," -f $no, (Q $line), (Q $cmd), (Q $arg), $cond, $eval, $isKnown))
}
if (-not $firstScene) { Write-Output "[ERROR] no 'scene' line"; exit 2 }

# --- start play mode (save backup, fonts, invincible)
Write-Output ("   scene " + $firstScene)
$startArgs = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", (Join-Path $PSScriptRoot "start.ps1"), "-Scene", $firstScene)
if (-not $invincible) { $startArgs += "-NoInvincible" }
$out = & $ps @startArgs
$out | Select-Object -Last 1 | ForEach-Object { Write-Output ("       " + $_) }
if (-not ($out -match "playing")) {
    Write-Output "[ERROR] could not start play mode"; $out | ForEach-Object { Write-Output ("       " + $_) }
    # start.ps1 may have backed up the saves and pressed play already (play can begin late, after a recompile):
    # always clean up, or the next scenario finds the Editor "already playing" (2026-11-28). Not when it refused
    # because the user is playing (exit 3) or a previous run was not cleaned up (exit 4).
    if (-not ($out -match "already in play mode|was not cleaned up")) {
        & $ps -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot "end.ps1") | Select-Object -Last 1 | ForEach-Object { Write-Output ("       " + $_) }
    }
    exit 3
}

$resultFile = Join-Path $env:TEMP ("ct_scenario_" + $scenarioName + ".txt")
if (Test-Path $resultFile) { Remove-Item $resultFile -Force }
$code = "var steps = new ScenarioRunner.Step[] {`n" + ($steps -join "`n") + "`n};`nreturn ScenarioRunner.Begin(" + (Q $scenarioName) + ", steps, " + (Q $resultFile) + ", " + $(if ($StopOnFail) { "true" } else { "false" }) + ", " + $(if ($invincible) { "true" } else { "false" }) + ", " + $(if ($UpdateBaselines) { "true" } else { "false" }) + ", " + ([double]$Speed).ToString([Globalization.CultureInfo]::InvariantCulture) + "f);"
if ($Speed -gt 1) { Write-Output ("   speed x" + $Speed + " (key presses in real time)") }
$sw = [Diagnostics.Stopwatch]::StartNew()
$began = Invoke-UnityEval -Code $code -Timeout 60
$results = New-Object System.Collections.ArrayList
$knownHits = New-Object System.Collections.ArrayList
$done = $null
try {
    if ($began -ne "started") {
        Write-Output ("[ERROR] runner did not start: " + $began)
        Write-Output "        (a C# expression in the scenario does not compile? the message above names the line inside the generated code)"
    } else {
        # --- follow the result file
        $seen = 0; $quiet = 0
        while (-not $done) {
            Start-Sleep -Milliseconds 700
            $all = @(); if (Test-Path $resultFile) { $all = @(Get-Content $resultFile -Encoding UTF8) }
            for ($k = $seen; $k -lt $all.Count; $k++) {
                $c = $all[$k] -split "`t"
                switch ($c[0]) {
                    "STEP" { Write-Output ("{0,4}: {1}" -f $c[1], $c[2]) }
                    "INFO" { Write-Output ("       " + $c[2]) }
                    "PASS" { [void]$results.Add([pscustomobject]@{ no = $c[1]; ok = $true; text = $c[2]; detail = $c[3] }); Write-Output ("  [PASS] line {0}: {1}  -> {2}" -f $c[1], $c[2], $c[3]) }
                    "FAIL" { [void]$results.Add([pscustomobject]@{ no = $c[1]; ok = $false; text = $c[2]; detail = $c[3] }); Write-Output ("  [FAIL] line {0}: {1}  -> {2}" -f $c[1], $c[2], $c[3]); Write-Output ("         screenshot: " + (Join-Path $env:TEMP ("ct_playtest_capture\fail_" + $scenarioName + "_" + $c[1] + ".png"))) }
                    "KNOWN" { [void]$knownHits.Add($c[1]); Write-Output ("  [KNOWN] line {0}: {1}  -> {2}  (Tests/known_failures.tsv)" -f $c[1], $c[2], $c[3]) }
                    "DONE" { $done = $c }
                }
            }
            if ($all.Count -gt $seen) { $quiet = 0 } else { $quiet++ }
            $seen = $all.Count
            # nothing for 3 minutes: the Editor is stuck or play mode was stopped from outside
            if (-not $done -and $quiet -gt 260) { Write-Output "[ERROR] no progress for 3 minutes"; break }
        }
    }
}
finally {
    if (-not $KeepPlaying) {
        $endArgs = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", (Join-Path $PSScriptRoot "end.ps1"))
        if ($Chain) { $endArgs += "-NoReopen" }
        & $ps @endArgs | Where-Object { $_ -match "font assets|RESULT|WARN|ERROR" } | ForEach-Object { Write-Output ("       " + $_) }
    }
}

$fail = @($results | Where-Object { -not $_.ok })
$why = if ($done -and $done[3] -ne "end") { " (" + $done[3] + ")" } else { "" }
if (-not $done) { $why = " (not finished)" }
$knownNote = if ($knownHits.Count) { ", {0} known" -f $knownHits.Count } else { "" }
Write-Output ""
Write-Output ("RESULT {0}: {1} passed, {2} failed{5} in {3} s{4}" -f $scenarioName, ($results.Count - $fail.Count), $fail.Count, [int]$sw.Elapsed.TotalSeconds, $why, $knownNote)
foreach ($f in $fail) { Write-Output ("  FAIL line {0}: {1}  -> {2}" -f $f.no, $f.text, $f.detail) }
# rerun hint: start from the last mark before the first failure
if ($fail.Count -gt 0) {
    $first = [int]$fail[0].no
    $mk = $marks | Where-Object { $_.no -lt $first } | Select-Object -Last 1
    if ($mk) { Write-Output ("  rerun from the last mark before it: scenario.ps1 -Name {0} -From {1}" -f $scenarioName, $mk.name) }
}
if ($fail.Count -gt 0 -or -not $done -or $done[3] -eq "exception") { exit 1 } else { exit 0 }
