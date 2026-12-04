# 作業の締めの下書き（読むだけ。git の状態と文書は変えない。12-04）
#   1. 確かめの段階（L0〜L3）と、流すシナリオ（unity-playtest の affected.ps1）
#   2. 変えたファイルの種類ごとの一覧
#   3. code-map に行がない新しい .cs・ほかの人のファイル
#   4. 変更履歴の 1 項目とコミットメッセージの骨組み（中身の言葉は自分で書く）
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/finish-task/scripts/draft.ps1 [-Level]
#   -Level : 1 だけ（作業を始める前・確かめる前に段階を決める）
param([switch]$Level)

[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
$root = (Resolve-Path (Join-Path $PSScriptRoot "..\..\..\..")).Path
Set-Location $root
$git = Get-ChildItem (Join-Path $env:LOCALAPPDATA "Fork\gitInstance") -Directory -ErrorAction SilentlyContinue |
    Sort-Object { try { [version]$_.Name } catch { [version]"0.0" } } -Descending |
    ForEach-Object { Join-Path $_.FullName "cmd\git.exe" } | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $git) { Write-Output "[ERROR] git not found"; exit 2 }
$g = @("-c", "core.quotepath=false", "--no-pager")

# 変えたファイル（CT からの相対パス。フォントは数えない：毎回外す物）
$files = @()
foreach ($l in (& $git @g status --porcelain --untracked-files=all -- .)) {
    $p = $l.Substring(3).Trim('"')
    if ($p.Contains(" -> ")) { $p = $p.Substring($p.IndexOf(" -> ") + 4) }
    if ($p.StartsWith("CT/")) { $p = $p.Substring(3) }
    if ($p -like "*.meta") { continue }
    if ($p -like "Assets/Fonts/*") { continue }
    $files += [pscustomobject]@{ st = $l.Substring(0, 2).Trim(); path = $p }
}
if ($files.Count -eq 0) { Write-Output "変えたファイルはありません"; exit 0 }

# --- 種類
function Get-Kind([string]$p) {
    if ($p -like ".claude/*") { return "道具" }
    if ($p -like "Docs/*" -or $p -like "*.md") { return "文書" }
    if ($p -like "Tests/known_failures.tsv") { return "道具" }
    if ($p -like "Tests/*") { return "シナリオ" }
    if ($p -like "Assets/Script/*/Editor/*" -or $p -like "Assets/Script/*/Editor/*/*") { return "エディタのコード" }
    if ($p -like "Assets/Script/*") { return "ゲームのコード" }
    if ($p -like "Assets/Scenes/*") { return "シーン" }
    if ($p -like "Assets/Data/Dialogue/*") { return "会話" }
    if ($p -like "Assets/Images/*" -or $p -like "Assets/SE/*" -or $p -like "Assets/BGM/*" -or $p -like "*Presets*" -or $p -like "Assets/Data/Presentation/*") { return "見た目・音" }
    if ($p -like "ProjectSettings/*") { return "設定" }
    return "データ"
}
$byKind = $files | Group-Object { Get-Kind $_.path }

# --- 1. 段階（rules/tests.md「確かめの段階」）
$kinds = @($byKind | ForEach-Object { $_.Name })
$aff = & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root ".claude\skills\unity-playtest\scripts\affected.ps1")
$run = @($aff | Where-Object { $_ -match "^RUN\t" } | ForEach-Object { ($_ -split "`t")[1] } | Sort-Object -Unique)
$allAffected = @($aff | Where-Object { $_ -match "@all|base" }).Count -gt 0
$core = @($files | Where-Object { $_.path -match "^Assets/Script/(Save|Event/EventProcess|Input|Title)/" -and $_.path -notmatch "/Editor/" -or $_.path -like "ProjectSettings/EditorBuildSettings.asset" })
$lv = 0; $why = ""
if ($kinds | Where-Object { $_ -notin @("道具", "文書") }) { $lv = 1; $why = "エディタのコード・見た目・音・データ" }
if ($kinds | Where-Object { $_ -in @("ゲームのコード", "シーン", "会話", "シナリオ") }) { $lv = 2; $why = "ゲームのコード・シーン・会話・シナリオ" }
if ($core.Count -gt 0 -or $allAffected) { $lv = 3; $why = "セーブ・イベントの土台・遷移・Build Settings" }
Write-Output ("== 確かめの段階：L{0}（{1}）" -f $lv, $(if ($why) { $why } else { "文書と道具だけ" }))
switch ($lv) {
    0 { Write-Output "  何もしない（変えたスクリプトは 1 回動かす）" }
    1 { Write-Output "  check.ps1 -All（コンパイル・シーンチェック・Build Settings）。見た目・音はユーザーに" }
    2 { Write-Output "  check.ps1 -All ＋ シナリオ：$($run -join ', ')"; Write-Output "  scenario.ps1 -Affected -Speed 3（落ちたら表示された -From で流し直す）" }
    3 { Write-Output "  L2 ＋ ロードとつながり：full_run（シーンのつながりを変えたとき）"; Write-Output "  シナリオ：$($run -join ', ')" }
}
$nomap = @($aff | Where-Object { $_ -match "^NOMAP" })
if ($nomap.Count) { Write-Output "  表にないファイル（affected.tsv に行を足すか、手で決める）："; $nomap | ForEach-Object { Write-Output ("    " + $_) } }
if ($Level) { exit 0 }

# --- 2. 一覧
Write-Output ""
Write-Output "== 変えたファイル（種類ごと）"
foreach ($k in $byKind) {
    Write-Output ("  [" + $k.Name + "] " + $k.Count)
    $k.Group | Select-Object -First 12 | ForEach-Object { Write-Output ("    " + $_.st + " " + $_.path) }
    if ($k.Count -gt 12) { Write-Output ("    ...ほか " + ($k.Count - 12)) }
}

# --- 3. code-map・ほかの人
Write-Output ""
Write-Output "== code-map に行がない .cs（3. スクリプト一覧に足す）"
$map = [IO.File]::ReadAllText((Join-Path $root "Docs\code-map.md"), [Text.Encoding]::UTF8)
$miss = @($files | Where-Object { $_.path -like "Assets/Script/*.cs" -and $_.st -match "A|\?" } | Where-Object { -not $map.Contains([IO.Path]::GetFileName($_.path)) })
if ($miss.Count) { $miss | ForEach-Object { Write-Output ("  " + $_.path) } } else { Write-Output "  (なし)" }
Write-Output "== ほかの人が書いた .cs（コミットメッセージに「〇〇さんへ」）"
$others = 0
foreach ($f in ($files | Where-Object { $_.path -like "*.cs" -and (Test-Path -LiteralPath $_.path) })) {
    $line = Get-Content -LiteralPath $f.path -TotalCount 12 -Encoding UTF8 | Where-Object { $_ -match '\\author' } | Select-Object -First 1
    $name = if ($line) { ($line -replace '^.*\\author', '').Trim() } else { "" }
    if ($name -and $name -notmatch '^uh\b') { Write-Output ("  " + $f.path + "  <- " + $name); $others++ }
}
if ($others -eq 0) { Write-Output "  (なし)" }

# --- 4. 骨組み
$last = (& $git @g log -1 --format="%h %s").Trim()
Write-Output ""
Write-Output "== 変更履歴（Docs/変更履歴.md の一番上の日付の節へ）"
Write-Output ("- **（見出し：何ができるようになったか）**（ユーザーの指示）：（中身）。確かめ：L{0}、{1}。" -f $lv, $(if ($run.Count) { ($run -join "・") + " 合格" } else { "コンパイル" }))
Write-Output ""
Write-Output ("== コミットメッセージの骨組み（前回のコミット $last からの差分すべて）")
Write-Output "（1 行目：50 字くらいの要約）"
Write-Output ""
foreach ($k in $byKind) {
    $names = ($k.Group | Select-Object -First 4 | ForEach-Object { [IO.Path]::GetFileName($_.path) }) -join "・"
    Write-Output ("- " + $k.Name + "：（何を・なぜ）  [" + $names + $(if ($k.Count -gt 4) { " ほか" } else { "" }) + "]")
}
Write-Output ""
Write-Output "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
