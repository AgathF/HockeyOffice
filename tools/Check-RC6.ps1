#requires -Version 7.2
param([ValidateSet('Staff','Finance','Quota','Importance','Coverage','Coaches')][string[]]$Case=@('Staff','Finance','Quota','Importance'),[string]$Rc5Copy,[switch]$UiOnly,[string]$Rc5Roster)
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
$old=@{}
try {
    foreach($name in $Case){
        $root=Join-Path $PWD ('artifacts/rc6-'+$name+'-'+[guid]::NewGuid().ToString('N'))
        foreach($key in 'HOCKEY_HOME','LOCALAPPDATA','APPDATA','TEMP','TMP','HOCKEY_OPENING31','HOCKEY_G21_LOG'){
            if(!$old.ContainsKey($key)){$old[$key]=[Environment]::GetEnvironmentVariable($key)}
            $value=if($key -notin 'HOCKEY_OPENING31','HOCKEY_G21_LOG'){[IO.Directory]::CreateDirectory((Join-Path $root $key)).FullName}
            [Environment]::SetEnvironmentVariable($key,$value)
        }
        Write-Output $root
        $options=@()
        if($name -eq 'Staff' -and $UiOnly){$options+='ui'}
        if($name -eq 'Coverage' -and $Rc5Roster){Copy-Item -LiteralPath $Rc5Roster -Destination "$env:HOCKEY_HOME/before.csv"}
        if($name -in 'Coverage','Quota' -and $Rc5Copy){
            Copy-Item -LiteralPath $Rc5Copy -Destination "$root/test-rc5.hcoop"
            $options+=("$root/test-rc5.hcoop")
        }
        $class=if($name -eq 'Coaches'){'HockeyOffice.CoachFixture64'}else{"HockeyOffice.Rc6$name"}
        .\build.ps1 -Study $class
        if($LASTEXITCODE){throw "Build $name failed"}
        & .\artifacts\tests\Study.exe @options | Tee-Object -FilePath (Join-Path $root 'check.txt')
        if($LASTEXITCODE){throw "Study $name failed"}
    }
} finally {
    foreach($key in $old.Keys){[Environment]::SetEnvironmentVariable($key,$old[$key])}
    Pop-Location
}
