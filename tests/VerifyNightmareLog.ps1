# Legacy Nightmare test: validates the retired player-attack trigger only.
# Use VerifyNightmareAfterMoveLog.ps1 for the current rule.
param(
    [Parameter(Mandatory = $true)]
    [string]$LogPath
)

$ErrorActionPreference = 'Stop'
$lines = Get-Content -LiteralPath $LogPath
$checks = [ordered]@{}
$checks['card registered in Lady Avalon pool'] = [bool]($lines | Where-Object { $_ -match 'Registered card: NightmareWhisper .*-> LadyAvalonCardPool' })
$checks['Nightmare power registered'] = [bool]($lines | Where-Object { $_ -match 'Registered power: NightmarePower' })
$checks['all auto registrations succeeded'] = [bool]($lines | Where-Object { $_ -match 'AutoRegister.*14 operation\(s\), 14 succeeded, 0 failed' })

$applied = @($lines | Where-Object { $_ -match 'Nightmare applied .*\+3, total=3\.' })
$triggered = @($lines | Where-Object { $_ -match 'Nightmare triggered .*neutral=3, remaining=0\.' })
$checks['three stacks applied and consumed by later attack'] = $applied.Count -gt 0 -and $triggered.Count -gt 0

$nightmareDream = @($lines | Where-Object { $_ -match 'Dream applied to .*NIGHTMARE_WHISPER .*\+2 layers.*\+12 damage' })
$nightmareAwake = @($lines | Where-Object { $_ -match 'Dream awakened .*NIGHTMARE_WHISPER .*pendingDamage=12' })
$nightmareSettled = @($lines | Where-Object { $_ -match 'Dream settled .*NIGHTMARE_WHISPER .*\+12 damage' })
$checks['Whisper Dream applies, awakens and settles bonus'] = $nightmareDream.Count -gt 0 -and $nightmareAwake.Count -gt 0 -and $nightmareSettled.Count -gt 0

$sequence = $false
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -notmatch 'playing card LADY_AVALON_CARD_NIGHTMARE_WHISPER') { continue }
    $j = $i + 1
    while ($j -lt $lines.Count -and $lines[$j] -notmatch 'playing card LADY_AVALON_CARD_') { $j++ }
    if ($j -ge $lines.Count) { continue }
    $window = $lines[($i + 1)..($j - 1)]
    if (($window | Where-Object { $_ -match 'Nightmare applied .*\+3, total=3\.' }) -and
        -not ($window | Where-Object { $_ -match 'Nightmare triggered' })) {
        $sequence = $true
        break
    }
}
$checks['Whisper does not trigger newly applied stacks'] = $sequence
$checks['no Nightmare icon loading warning'] = -not [bool]($lines | Where-Object { $_ -match '(Missing resource path|Missing sprite).*NightmarePower' })

$failed = 0
foreach ($name in $checks.Keys) {
    if ($checks[$name]) { Write-Output "PASS $name" }
    else { Write-Output "FAIL $name"; $failed++ }
}
Write-Output "$($checks.Count - $failed)/$($checks.Count) passed"
if ($failed -gt 0) { exit 1 }

