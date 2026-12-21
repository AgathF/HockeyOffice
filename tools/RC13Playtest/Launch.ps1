# Windows, PowerShell 7. Use a newly unpacked Windows RC12 directory.
param([Parameter(Mandatory)][string]$Game,[Parameter(Mandatory)][string]$Out)
$ErrorActionPreference='Stop'
$gameDir=(Resolve-Path -LiteralPath $Game).Path
$exe=Join-Path $gameDir 'HockeyOffice.exe'
$start=Join-Path $gameDir 'Start-HockeyOffice.cmd'
if((Get-FileHash $exe).Hash -ne '12be492605e47d6ce5d8fbffed88ba377c5997d7bc0cf07efd81cbf1b1783ccd' -or
   (Get-FileHash $start).Hash -ne '5e55ec6ebacfc5f66fa746f4af93ff96af730c002fda627f6a1ef74a4efdcd6e'){throw 'RC12 required'}
if(Test-Path -LiteralPath $Out){throw 'Use a new output directory'}
$root=(New-Item $Out -ItemType Directory).FullName
Add-Type -AssemblyName System.Drawing
if(-not ('LaunchRC13' -as [type])){
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class LaunchRC13 {
 [DllImport("user32.dll")]public static extern bool PrintWindow(IntPtr window,IntPtr dc,int flags);
 [DllImport("user32.dll")]public static extern bool GetWindowRect(IntPtr window,out RECT rc);
 [StructLayout(LayoutKind.Sequential)]public struct RECT {public int x,y,r,b;}
}
'@
}
function Find-RC13Window {Get-Process HockeyOffice -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $exe}}
if(Find-RC13Window){throw 'Copy already running'}
$old=$env:LOCALAPPDATA
try{
 $env:LOCALAPPDATA=$root
 Start-Process -FilePath $env:ComSpec -ArgumentList '/d /c Start-HockeyOffice.cmd' -WorkingDirectory $gameDir -WindowStyle Hidden
} finally {$env:LOCALAPPDATA=$old}
for($i=0;$i -lt 100;$i++){
 Start-Sleep -Milliseconds 150
 $p=Find-RC13Window
 if($p -and $p.MainWindowHandle -ne 0){break}
}
if(!$p -or !$p.MainWindowHandle){throw 'No window'}
Start-Sleep -Milliseconds 1200
$p.Refresh()
$hw=$p.MainWindowHandle
$rc=New-Object 'LaunchRC13+RECT'
if(![LaunchRC13]::GetWindowRect($hw,[ref]$rc)){throw 'Size unavailable'}
$bitmap=[Drawing.Bitmap]::new(($rc.r-$rc.x),($rc.b-$rc.y))
$graphics=[Drawing.Graphics]::FromImage($bitmap)
$dc=$graphics.GetHdc()
try{$printed=[LaunchRC13]::PrintWindow($hw,$dc,2)}finally{$graphics.ReleaseHdc($dc);$graphics.Dispose()}
$bitmap.Save("$root\window.png",[Drawing.Imaging.ImageFormat]::Png)
"$($p.MainWindowTitle) $($bitmap.Width)x$($bitmap.Height) print=$printed" | Tee-Object "$root\launch.txt"
$bitmap.Dispose()
if($p.CloseMainWindow() -and $p.WaitForExit(6000)){'closed' | Tee-Object "$root\launch.txt" -Append}
else{throw "Inspect the window belonging to process $($p.Id)"}
