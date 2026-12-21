param([switch]$Check)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$todo = Join-Path $root 'sela-development-todo.md'
$result = Join-Path $root 'sela-development-result.md'
$done = [string][char]0x2705
$busy = [char]::ConvertFromUtf32(0x1F6A7)
$entries = @{}
$sections = [ordered]@{}
$section = 'Dokumentasi'
$inLog = $false
foreach ($line in Get-Content -LiteralPath $todo -Encoding UTF8) {
    if ($line -match '^## (.+)$') {
        $section = $Matches[1]
        $inLog = $section -eq 'Log progres dan keputusan'
        if ($section -eq 'Status') { $section = 'Dokumentasi' }
        continue
    }
    if ($inLog -and $line -match '^\|\s*(\d{4}-\d{2}-\d{2})\s*\|\s*([A-Z]+-\d+)\s*\|\s*((?:\\\||[^|])+?)\s*\|\s*((?:\\\||[^|])*?)\s*\|\s*$') {
        $entries[$Matches[2]] = @{ Date = $Matches[1]; Evidence = $Matches[3].Trim(); Next = $Matches[4].Trim() }
        continue
    }
    if ($line -match '^- \[(?<mark>.)\] (?:(?<work>' + $busy + ') )?\*\*(?<id>[A-Z]+-\d+)\*\* (?<title>.+)$') {
        if (-not $sections.Contains($section)) { $sections[$section] = @() }
        $mark = $Matches['mark']
        $work = $Matches['work']
        if ($mark -ne $done -and $mark -ne ' ') { throw "Invalid status: $line" }
        if ($mark -eq $done -and $work) { throw "Conflicting status: $line" }
        $sections[$section] += @{ Id = $Matches['id']; Title = $Matches['title']; Done = $mark -eq $done; Active = [bool]$work }
    } elseif ($line -match '^- \[') {
        throw "Invalid checklist item: $line"
    }
}
$items = @($sections.Values | ForEach-Object { $_ })
$completed = @($items | Where-Object Done)
$active = @($items | Where-Object Active)
$seen = @{}
foreach ($item in $items) {
    if ($seen.ContainsKey($item.Id)) { throw "Duplicate item: $($item.Id)" }
    $seen[$item.Id] = $true
    if ($item.Done -and (-not $entries.ContainsKey($item.Id) -or -not $entries[$item.Id].Evidence)) {
        throw "Missing evidence for $($item.Id). Add a dated row to the progress log."
    }
}
$output = @(
    '# Sela - Hasil Pengembangan MVP'
    ''
    '> Dihasilkan oleh scripts/Sync-DevelopmentResult.ps1 dari [checklist dan log progres](sela-development-todo.md). Perbarui sumber untuk mengubah laporan.'
    ''
    "Selesai: **$($completed.Count)** | Dikerjakan: **$($active.Count)** | Belum mulai: **$($items.Count - $completed.Count - $active.Count)**"
)
foreach ($name in $sections.Keys) {
    $output += '', "## $name", ''
    foreach ($item in $sections[$name]) {
        $status = if ($item.Done) { "[$done]" } elseif ($item.Active) { "[ ] $busy" } else { '[ ]' }
        $output += "- $status **$($item.Id)** $($item.Title)"
        if (($item.Done -or $item.Active) -and $entries.ContainsKey($item.Id)) {
            $entry = $entries[$item.Id]
            $evidence = $entry.Evidence.Replace('\|', '|')
            $output += "  - **$($entry.Date)** $evidence"
            if ($entry.Next) { $output += "  - Langkah berikutnya: $($entry.Next.Replace('\|', '|'))" }
        }
    }
}
$content = ($output -join "`n") + "`n"
if ($Check) {
    if (-not (Test-Path -LiteralPath $result) -or ([IO.File]::ReadAllText($result) -replace "\r\n", "\n") -cne $content) {
        throw 'Development result is stale. Run scripts/Sync-DevelopmentResult.ps1.'
    }
} else {
    [IO.File]::WriteAllText($result, $content, [Text.UTF8Encoding]::new($false))
}
