# Windows, PowerShell 7 and Node 26. Run inside a copy of Research-G3.
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    function Invoke-ResearchStep([string]$Script,[string[]]$Params=@()) {
        Write-Host "Running $Script $Params"
        & node $Script @Params
        if($LASTEXITCODE -ne 0){throw "Failed at $Script $Params"}
    }
    $BaseDirectory = if ($env:G3_BASE) { $env:G3_BASE } else { '..\HockeyOffice-Rolling' }
    foreach ($item in (Import-Csv -LiteralPath 'baseline-sha256.csv')) {
        $path = Join-Path $BaseDirectory $item.path
        if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $item.sha256) {throw "Different game input $path"}
    }
    foreach ($league in 'KHL','VHL','MHL','FA','ALL') {
        Invoke-ResearchStep 'positions.mjs' @($league)
    }
    foreach ($name in 'opening','model','experiments','goalie-episodes','skater-study','goalie-study','hand-study','database','catalog') {
        Invoke-ResearchStep "$name.mjs"
    }
    Get-Content -LiteralPath 'coverage.csv','checks.csv','samples.csv'
} finally { Pop-Location }
