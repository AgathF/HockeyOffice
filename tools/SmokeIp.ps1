[CmdletBinding()]
param([Parameter(Mandatory)][string]$Zip)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$run=[IO.Directory]::CreateDirectory((Join-Path $root ('artifacts\ip-smoke-'+[guid]::NewGuid().ToString('N')))).FullName
$before=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31)
try {
    Write-Output "Results $run"
    $env:TEMP=$env:TMP=$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory("$run\private").FullName
    $env:HOCKEY_OPENING31=$null
    Expand-Archive -LiteralPath $Zip -DestinationPath "$run\game"
    $csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    foreach ($test in 'SmokeIp','SmokeG2','SmokeG31') {
        & $csc /nologo /optimize+ /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$run\$test.exe" "$PSScriptRoot\$test.cs"
        if($LASTEXITCODE){throw "compile $test"}
        Push-Location "$run\game"
        try {
            $params=@("$run\game\HockeyOffice.exe")
            if($test -eq 'SmokeG31'){$params+='none'}
            $params+="$run\screens"
            & "$run\$test.exe" @params
            if($LASTEXITCODE){throw "failed $test"}
        } finally {Pop-Location}
    }
    (Get-FileHash "$run\game\HockeyOffice.exe").Hash
} finally {
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31=$before
}
