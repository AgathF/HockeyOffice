#requires -Version 7.2
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Series,[switch]$Resume,[ValidateRange(1,9)][int]$Workers=3)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$Series=(Resolve-Path -LiteralPath $Series).Path
$target=Join-Path $Series 'careers'
$launch=Join-Path $Series 'launch.json'
$tool=Join-Path $root 'tools/RC12Checks/rc12.mjs'
$lock=[IO.File]::Open("$Series/controller.lock",'OpenOrCreate','ReadWrite','None')
try {
    if ($Resume) {
        $o=Get-Content $launch -Raw | ConvertFrom-Json
        $Workers=$o.workers
        if (!(Test-Path "$target/matrix.json")) {throw 'Missing matrix'}
        if (Get-Process -Name Study -ErrorAction Ignore | Where-Object { !$_.Path -or $_.Path -eq "$($o.bin)\Study.exe" }) { throw 'Study still running' }
        foreach($file in Get-ChildItem -LiteralPath $target -Recurse -File -Filter writer.lock){
            $test=[IO.File]::Open($file.FullName,'Open','ReadWrite','None')
            $test.Dispose()
        }
        foreach($file in Get-ChildItem -LiteralPath $target -Recurse -File -Filter segment.json){
            $segment=Get-Content $file.FullName -Raw | ConvertFrom-Json
            if ($segment.pid -and (Get-Process -Id $segment.pid -ErrorAction Ignore)) {throw 'Check controller PID before resume'}
        }
        if (Get-ChildItem -LiteralPath $target -Recurse -File -Filter STOP){throw 'STOP present'}
        node "$PSScriptRoot/progress.mjs" $Series verify
        if ($LASTEXITCODE) {throw 'Resume prefix verification failed'}
        $action='resume-matrix'
    } else {
        if ((Test-Path $launch) -or (Test-Path $target)) {throw 'Existing run. Use -Resume after all writers exit.'}
        $r=Get-Content "$Series/checked.json" -Raw | ConvertFrom-Json
        if (!$r.probe -or !$r.verified -or $r.profile -ne 'four' -or $r.version -cne '0.42.0-rc17-ai') {throw 'Missing preflight'}
        $cmd="pwsh -NoProfile -File '$PSCommandPath' -Series '$Series' -Resume"
        $o=[ordered]@{started=[DateTime]::UtcNow.ToString('o');workers=$Workers;game=$r.game;checks=$r.checks;
            version=$r.version;study=$r.study;bin=$r.bin;resume=$cmd;pin=$r.pin;ready=$r.ready;readyHash=$r.readyHash}
        $action='matrix'
    }
    if ((Test-Path (Join-Path (Split-Path $o.ready) 'BLOCKED.json')) -or
        (Get-FileHash $o.ready).Hash -ne $o.readyHash) {throw 'Review handoff before running'}
    $binding=Get-Content "$Series/checked.json" -Raw | ConvertFrom-Json
    $free=[long](node -p "require('os').freemem()")
    if($free -lt 3GB){throw 'Insufficient free RAM'}
    if($binding.version -cne '0.42.0-rc17-ai' -or $binding.game -cne $o.game -or $binding.pin -ne $o.pin -or
       (Get-FileHash "$Series/bound.json").Hash -ne $binding.binding -or
       (Get-FileHash "$($o.bin)/HockeyOffice.exe").Hash -ne $binding.exe){throw 'Game or checks changed'}
    if ((Get-FileHash "$($o.bin)/pin.json").Hash -ne $o.pin) {throw 'Changed pin'}
    if ((Get-PSDrive -Name ([IO.Path]::GetPathRoot($Series).Substring(0,1))).Free -lt 30GB){throw 'Check free space'}
    $load=if($Workers -gt 1){'parallel'}else{'solo'}
    $flags=@('--profile=four',"--bin=$($o.bin)","--accept=$($o.game)","--load=$load",'--interval=30',"--workers=$Workers")
    node $tool verify @flags
    if($LASTEXITCODE){throw 'Changed runtime'}
    if(!$Resume){$o | ConvertTo-Json | Out-File -LiteralPath $launch -NoNewline -Encoding utf8 -NoClobber}
    $name=Join-Path $Series ($action+'-'+(Get-Date -Format yyyyMMdd-HHmmssfff))
    $argv=@($tool,$action,$target)+$flags | ForEach-Object {'"'+$_+'"'}
    $process=Start-Process -FilePath (Get-Command node).Source -ArgumentList $argv -WindowStyle Hidden -WorkingDirectory $root -RedirectStandardOutput "$name.log" -RedirectStandardError "$name.err" -PassThru
    Write-Output "Controller $($process.Id) $action $target"
    node "$PSScriptRoot/progress.mjs" $Series watch $process.Id
    $process.WaitForExit()
    node "$PSScriptRoot/progress.mjs" $Series final
    if($LASTEXITCODE){throw 'Final progress verification failed'}
    if($process.ExitCode){throw "Check independent failures in $name.err"}
} finally { $lock.Dispose() }
