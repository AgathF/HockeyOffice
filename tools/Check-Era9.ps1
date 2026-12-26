[CmdletBinding()]
param(
    [int[]]$Seeds = @(5126,9127,20261226),
    [ValidateRange(1,20)][int]$Years = 15,
    [switch]$SkipAugustProbe
)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    & .\build.ps1 -Study HockeyOffice.Era9Test
    $folder = New-Item -ItemType Directory -Path ("artifacts/eras9-" + [guid]::NewGuid().ToString('N'))
    $slots = @()
    foreach ($seed in $Seeds) {
        $log = & .\artifacts\tests\Study.exe $seed $Years
        if ($LASTEXITCODE) { throw "Era9Test failed for seed $seed" }
        $dir = $log[0]
        Write-Host $dir
        $seasons = Import-Csv "$dir/world.csv"
        $roles = Import-Csv "$dir/roles.csv"
        $seasons | Export-Csv "$folder/G9-Era.csv" -NoTypeInformation -Encoding UTF8 -Append
        $roles | Export-Csv "$folder/G9-EraRoles.csv" -NoTypeInformation -Encoding UTF8 -Append
        if ($seasons.Count -ne ($Years + 1) -or $roles.Count -ne (4 * ($Years + 1))) { throw "Incomplete series $seed" }
        foreach ($row in $seasons) {
            if ($row.read_ok -eq '-1' -or $row.duplicate_players -ne '0' -or $row.duplicate_staff -ne '0' -or
                $row.duplicate_pro_posts -ne '0' -or $row.mhl_technical -ne '0') {
                throw "Check seed $seed, year $($row.august) in $dir/world.csv"
            }
            if ($row.read_ok -eq '1' -and [int]$row.august -gt 2026) {
                $slots += "$dir/world-$($row.august).xml"
            }
        }
        if ($roles | Where-Object { $_.league -eq 'MHL' -and [int]$_.august -gt 2026 -and $_.thin -ne '0' }) {
            throw "MHL depth after annual intake, seed $seed"
        }
    }
    if (!$SkipAugustProbe) {
        & .\build.ps1 -Study HockeyOffice.EraAugust9Test
        foreach ($slot in $slots) {
            $log = & .\artifacts\tests\Study.exe $slot
            if ($LASTEXITCODE) { throw "EraAugust9Test failed on $slot" }
            $dir = $log[0]
            Import-Csv "$dir/probe.csv" | Export-Csv "$folder/G9-EraAugust.csv" -NoTypeInformation -Encoding UTF8 -Append
            Write-Host $dir
        }
    }
    Write-Output $folder.FullName
} finally {
    Pop-Location
}
