param(
    [Parameter(Mandatory = $true)]
    [string]$LogPath
)

$ErrorActionPreference = 'Stop'
$lines = Get-Content -LiteralPath $LogPath
$played = 0
$valid = 0

for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -notmatch 'playing card LADY_AVALON_CARD_PETAL_SHOWER') { continue }
    $played++
    $end = $i + 1
    while ($end -lt $lines.Count -and
        $lines[$end] -notmatch 'playing card LADY_AVALON_CARD_') { $end++ }
    $window = @($lines[($i + 1)..($end - 1)])
    $falling = @($window | Where-Object { $_ -match 'Falling Flower resolved: consumed=(\d+)\.' })
    $resolved = @($window | Where-Object { $_ -match 'Petal Shower resolved: consumed=(\d+), blockGrants=(\d+)\.' })
    $grants = @($window | Where-Object { $_ -match 'Petal Shower block grant (\d+)/(\d+): gained=' })
    if ($falling.Count -ne 1 -or $resolved.Count -ne 1) { continue }

    [void]($falling[0] -match 'consumed=(\d+)')
    $consumed = [int]$Matches[1]
    [void]($resolved[0] -match 'consumed=(\d+), blockGrants=(\d+)')
    $reportedConsumed = [int]$Matches[1]
    $reportedGrants = [int]$Matches[2]
    if ($consumed -ne $reportedConsumed -or $grants.Count -ne $consumed -or
        $reportedGrants -ne $consumed) { continue }

    $ordered = $true
    for ($j = 0; $j -lt $grants.Count; $j++) {
        [void]($grants[$j] -match 'block grant (\d+)/(\d+): gained=')
        if ([int]$Matches[1] -ne $j + 1 -or [int]$Matches[2] -ne $consumed) {
            $ordered = $false
            break
        }
    }
    if ($ordered) { $valid++ }
}

if ($played -gt 0 -and $valid -eq $played) {
    Write-Output "PASS $valid/$played Petal Shower plays: one Falling Flower event and one native Block grant per consumed Petal"
} else {
    Write-Output "FAIL $valid/$played Petal Shower plays passed"
    exit 1
}
