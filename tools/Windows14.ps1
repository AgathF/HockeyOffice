#requires -Version 7.2
param([Parameter(Mandatory)][string]$Game,[ValidateSet('before','after','money','catalog','leagues','match','edits','economy','links','components','sale','questions','nhl','finance','starts')][string]$Mode='after')
$ErrorActionPreference='Stop'
$dir=(Resolve-Path -LiteralPath $Game).Path
$version=(Get-Content -LiteralPath "$dir\VERSION" -Raw).Trim()
if($version -notin '0.42.0-rc13-g43-save','0.42.0-rc14-windows','0.42.0-rc14-nhl','0.42.0-rc14-finance','0.42.0-rc14-integration'){throw "Unexpected version $version"}
$root=Join-Path $PSScriptRoot ("..\artifacts\ui-"+$Mode+"-"+(Get-Date -Format 'HHmmssfff'))
$vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
$csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
$definition=if($version -in '0.42.0-rc14-windows','0.42.0-rc14-nhl','0.42.0-rc14-finance','0.42.0-rc14-integration'){'/define:RC14'}else{'/define:RC13'}
if(($Mode -eq 'before') -ne ($version -eq '0.42.0-rc13-g43-save')){throw 'Wrong game for this scenario'}
& $csc $definition /nologo /target:exe /langversion:7.3 /codepage:65001 "/win32manifest:$PSScriptRoot\..\app.manifest" "/out:$dir\Windows14.exe" "$PSScriptRoot\Windows14.cs"
if($LASTEXITCODE){throw 'Driver compilation failed'}
Write-Output $root
$p=Start-Process -FilePath "$dir\Windows14.exe" -WorkingDirectory $dir -WindowStyle Hidden -ArgumentList ('"'+$root+'" '+$Mode) -PassThru
if(!$p.WaitForExit(240000)){ $p.Kill(); throw "Timed out, inspect $root" }
Get-Content "$root\ui.log"
if($p.ExitCode){throw 'UI check failed'}
