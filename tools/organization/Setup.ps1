[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Root,[switch]$SkipLocalAudit)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Core.ps1')
Initialize-Organization $Root
Ensure-GameDirectories
foreach ($rel in @('Development','Experiments','Research','Archive','Docs','Docs/Organization','Tests','Tools',
    'Tests/G4.3/Performance','Tests/G4.3/SeasonStatistics','Tests/G4.3/Finance','Tests/G4.3/CSKA',
    'Tests/G4.3/LongCareers','Tests/G4.3/Saves','Tests/G4.3/Network-DEFERRED','Tests/G4.3/UserFeedback')) {
    Ensure-Directory (Join-Path $script:OrgRoot $rel)
}
function Copy-NewOrSame([string]$Source,[string]$Destination) {
    Assert-PlainPath $Destination
    if (Test-Path -LiteralPath $Destination) {
        if (!(Test-Path -LiteralPath $Destination -PathType Leaf) -or
            (Get-FileHash -LiteralPath $Source).Hash -ine (Get-FileHash -LiteralPath $Destination).Hash) {
            throw "Existing file differs; not overwritten: $Destination"
        }
    } else { [IO.File]::Copy($Source,$Destination,$false) }
}
function New-SafeLink([string]$Path,[string]$Target,[string]$Arguments,[string]$Working,[string]$Icon) {
    Assert-PlainPath $Path
    $shell=New-Object -ComObject WScript.Shell
    if (Test-Path -LiteralPath $Path) {
        $existing=$shell.CreateShortcut($Path)
        if ($existing.TargetPath -ine $Target -or $existing.Arguments -cne $Arguments) {
            Write-Warning "Existing shortcut left unchanged: $Path"
        }
        return
    }
    $shortcut=$shell.CreateShortcut($Path)
    $shortcut.TargetPath=$Target
    $shortcut.Arguments=$Arguments
    $shortcut.WorkingDirectory=$Working
    if ($Icon) { $shortcut.IconLocation=$Icon }
    $shortcut.Save()
}
$repoRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$out=Join-Path $repoRoot 'artifacts\organization'
$launcher=Join-Path $script:GameRoot 'Launcher\HockeyOffice.Launcher.exe'
$stable=Join-Path $script:OrgRoot 'Work-0419\artifacts\HockeyOffice-Windows-0.41.9.zip'
$preview=Join-Path $script:OrgRoot 'Work-042-Preview\artifacts\HockeyOffice-Windows-0.41.9-G5-Preview.zip'
if(!(Test-Path -LiteralPath $launcher)){
    & (Join-Path $PSScriptRoot 'Build.ps1')
    Copy-NewOrSame "$out\HockeyOffice.Launcher.exe" $launcher
}
$job=Start-Process -FilePath $launcher -WindowStyle Hidden -ArgumentList @('--setup',('"'+$stable+'"'),('"'+$preview+'"')) -Wait -PassThru
if ($job.ExitCode) {throw "Setup failed. See $script:GameRoot\Launcher\setup-error.log"}
function New-LaunchLink([string]$Relative,[string]$Action) {
    New-SafeLink (Join-Path $script:OrgRoot $Relative) $launcher $Action (Split-Path $launcher -Parent) ($launcher+',0')
}
New-LaunchLink 'Запустить HockeyOffice.lnk' '--play'
New-LaunchLink 'Лаунчер HockeyOffice.lnk' ''
New-LaunchLink 'Game/Current/Запустить.lnk' '--play'
New-LaunchLink 'Game/Current/Принятая версия.lnk' '--accepted'
New-LaunchLink 'Game/Current/Открыть папку игры.lnk' '--current-folder'
New-LaunchLink 'Game/Previous/Открыть предыдущую.lnk' '--previous-folder'
New-LaunchLink 'Game/Previous/Выбрать или откатить.lnk' ''
New-LaunchLink 'Game/Candidates/Установить или выбрать.lnk' ''
New-LaunchLink 'Game/Candidates/Играть в G5 Preview.lnk' '--preview'
foreach ($pair in @(
    @{path='Work-0419'; link='Development/0.41.9 - исходники.lnk'},
    @{path='Work-042-RC1'; link='Development/0.42 RC1 - в работе.lnk'},
    @{path='Work-042-Preview'; link='Experiments/0.41.9 + G5 Preview.lnk'},
    @{path='Work-Project-Organization/tools/organization'; link='Tools/Лаунчер и аудит.lnk'},
    @{path='HockeyOffice-Goals.md'; link='Docs/Актуальные Goals.lnk'},
    @{path='ROADMAP.md'; link='Docs/Дорожная карта.lnk'},
    @{path='Game/versions.json'; link='Docs/Реестр версий.lnk'}
)) {
    $target=Join-Path $script:OrgRoot $pair.path
    if (Test-Path -LiteralPath $target) {
        New-SafeLink (Join-Path $script:OrgRoot $pair.link) $target '' $script:OrgRoot ''
    }
}
foreach($file in Get-ChildItem -LiteralPath $PSScriptRoot -File -Filter '*.md'){
    $dest=if($file.Name -eq 'START-HERE.md'){Join-Path $script:OrgRoot 'НАЧАТЬ ЗДЕСЬ.md'}
        elseif($file.Name -eq 'G43.md'){Join-Path $script:OrgRoot 'Tests/G4.3/README.md'}
        else{Join-Path $script:OrgRoot ('Docs/Organization/'+$file.Name)}
    Copy-NewOrSame $file.FullName $dest
}
if(!$SkipLocalAudit){
    & (Join-Path $PSScriptRoot 'Audit-Local.ps1') -Root $script:OrgRoot -CreateNavigation -HashDuplicates
}
Write-Host "Ready: $launcher"
