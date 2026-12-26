#requires -Version 7.2
# Read-only. Only a verified ref (or verified bundle) may become a merge parent.
param([Parameter(Mandatory)][ValidateSet('Rosters','Staff')][string]$Part,
      [Parameter(Mandatory)][string]$Handoff)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$v="0.42.0-rc18-$($Part.ToLowerInvariant())"
$role=$Part.ToUpperInvariant()
$file=Join-Path $Handoff "$role-READY.json"
if(Test-Path -LiteralPath (Join-Path $Handoff "$role-BLOCKED.json")){throw "BLOCKED $Part"}
$raw=Get-Content -LiteralPath $file -Raw
$r=$raw | ConvertFrom-Json -AsHashtable
if($r.status -cne 'READY' -or $r.baseSha -cne '4bba412fd8365a63bd10ea9a0a5a5f1b7a382eba' -or
   $r.version -cne $v -or $r.branch -cne "experiment/v$v" -or $r.sha -cnotmatch '^[0-9a-f]{40}$' -or
   $r.gitTree -cnotmatch '^[0-9a-f]{40}$' -or !$r.checks -or
   $raw -cnotmatch '"date"\s*:\s*"\d{4}-\d\d-\d\dT[^"]+(Z|[+-]\d\d:\d\d)"'){throw 'Invalid receipt'}
$game=$r.worktree
if(![IO.Path]::IsPathFullyQualified($game) -or $r.report -ne (Join-Path $game "docs/RC18-$Part.md")){throw 'Wrong checkout/report path'}
function Read-Parent18([string[]]$Arguments){
    $x=git --no-optional-locks -C $game @Arguments
    if($LASTEXITCODE){throw "git $Arguments"}
    return $x
}
if((Read-Parent18 @('remote','get-url','origin')) -cne 'https://github.com/AgathF/HockeyOffice.git' -or
   (Read-Parent18 @('branch','--show-current')) -cne $r.branch -or
   (Read-Parent18 @('rev-parse','HEAD')) -cne $r.sha -or
   (Read-Parent18 @('rev-parse','HEAD^{tree}')) -cne $r.gitTree -or
   (Read-Parent18 @('merge-base',$r.baseSha,'HEAD')) -cne $r.baseSha -or
   (Read-Parent18 @('rev-parse',"$($r.baseSha)^{tree}")) -cne '5a2a23df288ca2b561596e8f0f1d75cbf3904b0e' -or
   (Read-Parent18 @('show','HEAD:VERSION')) -cne $v -or
   (Read-Parent18 @('status','--porcelain','--untracked-files=all'))){throw 'Wrong commit, ancestry or dirty tree'}
foreach($pair in @('windowsZip','windowsSha256'),@('sourceZip','sourceSha256'),@('exePath','exeSha256'),@('report','reportSha256')){
    $path=$r[$pair[0]]
    if(![IO.Path]::IsPathFullyQualified($path) -or $r[$pair[1]] -notmatch '^[0-9a-f]{64}$' -or
       (Get-FileHash -LiteralPath $path).Hash -ne $r[$pair[1]]){throw "Invalid $path"}
}
if((Get-Item -LiteralPath $r.exePath).VersionInfo.ProductVersion -cne $v){throw 'Wrong product version'}
$win=[IO.Compression.ZipFile]::OpenRead($r.windowsZip)
try{
    if(@($win.Entries | Where-Object FullName -ceq 'HockeyOffice.exe').Count -ne 1){throw 'Windows EXE count'}
    $stream=$win.GetEntry('HockeyOffice.exe').Open()
    try{if((Get-FileHash -InputStream $stream).Hash -ne $r.exeSha256){throw 'Wrong Windows EXE'}}finally{$stream.Dispose()}
}finally{$win.Dispose()}
# Compare the actual Source ZIP to a fresh archive from the accepted tree. No writes in the delivery.
function Read-Rc18Entries([IO.Compression.ZipArchive]$Archive){
    foreach($e in $Archive.Entries | Where-Object Name){
        $stream=$e.Open()
        try { $e.FullName+' '+(Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
    }
}
$proc=[Diagnostics.ProcessStartInfo]::new('git')
$proc.UseShellExecute=$false
$proc.RedirectStandardOutput=$true
$proc.CreateNoWindow=$true
$proc.WorkingDirectory=$game
foreach($arg in @('-c','core.autocrlf=true','archive','--format=zip',$r.gitTree,'--','.',
    ':(exclude)research/**',':(exclude)KHL_2026-08-01_research.json',':(exclude)docs/*.csv',
    ':(exclude)docs/*.log',':(exclude)docs/*.html',':(exclude)docs/*.png',':(exclude)docs/*.txt')){$proc.ArgumentList.Add($arg)}
$mem=[IO.MemoryStream]::new()
$p=[Diagnostics.Process]::Start($proc)
try {
    $p.StandardOutput.BaseStream.CopyTo($mem)
    $p.WaitForExit()
    if($p.ExitCode){throw 'Cannot read the accepted tree'}
    $mem.Position=0
    $fresh=[IO.Compression.ZipArchive]::new($mem,[IO.Compression.ZipArchiveMode]::Read)
    try { $expected=@(Read-Rc18Entries $fresh) } finally { $fresh.Dispose() }
} finally { $mem.Dispose(); $p.Dispose() }
$source=[IO.Compression.ZipFile]::OpenRead($r.sourceZip)
try {
    $actual=@(Read-Rc18Entries $source)
    if(Compare-Object $expected $actual -CaseSensitive){throw 'Source content differs from tree'}
} finally { $source.Dispose() }
$ref="refs/heads/$($r.branch)"
if($r.publicationStatus -ceq 'PUBLISHED_VERIFIED'){
    if((Read-Parent18 @('ls-remote','--exit-code','origin',$ref)) -cne ($r.sha+[char]9+$ref)){throw 'GitHub tip'}
}elseif($r.publicationStatus -ceq 'BUNDLE_VERIFIED'){
    if(![IO.Path]::IsPathFullyQualified($r.bundlePath) -or (Get-FileHash -LiteralPath $r.bundlePath).Hash -ne $r.bundleSha256 -or
       (Read-Parent18 @('bundle','list-heads',$r.bundlePath,$ref)) -cne "$($r.sha) $ref"){throw 'Bundle'}
    Read-Parent18 @('bundle','verify',$r.bundlePath)
}else{throw 'Unknown publication status'}
Write-Output "PASS $Part $($r.sha) tree $($r.gitTree) $($actual.Count) sources and Windows EXE $($r.exeSha256) $($r.publicationStatus)"
