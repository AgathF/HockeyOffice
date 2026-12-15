[CmdletBinding()]
param([switch]$Tests)
$ErrorActionPreference='Stop'
$root=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$out=Join-Path $root 'artifacts\organization'
[void][IO.Directory]::CreateDirectory($out)
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$project=[xml](Get-Content -LiteralPath "$root\HockeyOffice.csproj" -Raw -Encoding UTF8)
$required=@($project.Project.ItemGroup.GameData.Include.Split(';')) + @('KHL_2026-08-01_research.json')
foreach($part in 'AwardArt','Portraits','Sound'){
    $filter=if($part -eq 'Sound'){'*.mp3'}else{'*.jpg'}
    $required+=@(Get-ChildItem -LiteralPath "$root\$part" -File -Filter $filter | Sort-Object Name | ForEach-Object {"$part\$($_.Name)"})
}
if($required.Count -lt 558){throw "Incomplete resource list ($($required.Count))"}
[IO.File]::WriteAllLines("$out\required.txt",[string[]]$required)
Add-Type -AssemblyName System.Drawing
$bmp=[Drawing.Bitmap]::new(64,64)
$g=[Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode='AntiAlias'
$g.Clear([Drawing.Color]::FromArgb(19,54,76))
$cyan=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(82,226,210))
$g.FillRectangle($cyan,9,10,9,44)
$g.FillRectangle($cyan,46,10,9,44)
$g.FillRectangle($cyan,16,28,32,8)
$g.FillEllipse([Drawing.Brushes]::White,22,44,20,9)
$ico=[Drawing.Icon]::FromHandle($bmp.GetHicon())
$stream=[IO.File]::Create("$out\launcher.ico")
try{$ico.Save($stream)}finally{$stream.Dispose();$g.Dispose();$bmp.Dispose();$cyan.Dispose();$ico.Dispose()}
$flags=@('/nologo','/langversion:5','/optimize+','/codepage:65001','/r:System.IO.Compression.dll','/r:System.Web.Extensions.dll',
    '/r:System.Drawing.dll','/r:System.Windows.Forms.dll',"/resource:$out\required.txt,required.txt","/win32icon:$out\launcher.ico",
    "$PSScriptRoot\Package.cs","$PSScriptRoot\Catalog.cs","$PSScriptRoot\Launcher.cs")
& $csc /target:winexe "/out:$out\HockeyOffice.Launcher.exe" @flags
if($LASTEXITCODE){throw 'Launcher build failed'}
if($Tests){
    & $csc /target:exe /main:HockeyOffice.Launcher.Tests "/out:$out\Checks.exe" @flags "$PSScriptRoot\Tests.cs"
    if($LASTEXITCODE){throw 'Test build failed'}
}
