param(
    [Parameter(Mandatory = $true)]
    [string]$LogPath
)

$ErrorActionPreference = 'Stop'
$lines = Get-Content -LiteralPath $LogPath
$checks = [ordered]@{}
$checks['Nightmare power registered'] = [bool]($lines | Where-Object {
    $_ -match 'Registered power: NightmarePower'
})
$checks['Nightmare Whisper registered'] = [bool]($lines | Where-Object {
    $_ -match 'Registered card: NightmareWhisper .*-> LadyAvalonCardPool'
})

$completed = @{}
$triggers = 0
$validSequence = $true
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'Nightmare attack completed enemy=(-?\d+)\.') {
        $completed[$Matches[1]] = $i
    }
    if ($lines[$i] -match 'Nightmare triggered enemy=(-?\d+): layers=(\d+), neutral=(\d+), hpLost=(\d+), killed=(True|False), remaining=(\d+)\.') {
        $enemy = $Matches[1]
        $layers = [int]$Matches[2]
        $neutral = [int]$Matches[3]
        $remaining = [int]$Matches[6]
        $triggers++
        if (-not $completed.ContainsKey($enemy) -or
            $completed[$enemy] -ge $i -or
            $layers -le 0 -or $layers -ne $neutral -or $remaining -ne 0) {
            $validSequence = $false
        }
        [void]$completed.Remove($enemy)
    }
}
$checks['at least one Nightmare trigger logged'] = $triggers -gt 0
$checks['each trigger followed a distinct completed attack with equal neutral damage'] = $validSequence -and $triggers -gt 0
$checks['no Nightmare icon loading warning'] = -not [bool]($lines | Where-Object {
    $_ -match '(Missing resource path|Missing sprite).*NightmarePower'
})

$failed = 0
foreach ($name in $checks.Keys) {
    if ($checks[$name]) { Write-Output "PASS $name" }
    else { Write-Output "FAIL $name"; $failed++ }
}
Write-Output "$($checks.Count - $failed)/$($checks.Count) passed"
if ($failed -gt 0) { exit 1 }


