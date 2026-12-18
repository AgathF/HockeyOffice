# Run after build.ps1 -Study HockeyOffice.ClubParity232. Only override the study's copy.
[CmdletBinding()]
param([string]$CompilerPath)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    if (!$CompilerPath) {
        $locator=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
        $CompilerPath=& $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
    }
    $source=(Resolve-Path Staff62.cs).Path
    $rsp=[IO.File]::ReadAllText((Resolve-Path artifacts/Study.exe.rsp).Path)
    if (!$rsp.Contains('/main:HockeyOffice.ClubParity232') -or !$rsp.Contains('"'+$source+'"')) {
        throw 'Build the ClubParity232 study with Roslyn first.'
    }
    $original=[IO.File]::ReadAllText($source)
    $sample=$original.Replace('.35*salary*(d.Until-Day)', '.55*salary*(d.Until-Day)')
    if ($sample -ceq $original) {throw 'Expected coefficient not found.'}
    $dir=(Resolve-Path artifacts/tests).Path
    $copy=Join-Path $dir 'StaffFormula232.cs'
    $file=Join-Path $dir 'Formula232.rsp'
    $out=Join-Path $dir 'Formula232.exe'
    $study=Join-Path $dir 'Study.exe'
    if (!$rsp.Contains('"/out:'+$study+'"')) {throw 'Unexpected study output.'}
    [IO.File]::WriteAllText($copy,$sample)
    [IO.File]::WriteAllText($file,$rsp.Replace($source,$copy).Replace($study,$out),[Text.Encoding]::UTF8)
    & $CompilerPath /noconfig "@$file"
    if($LASTEXITCODE){throw 'Isolated compilation failed.'}
    $result=& $out formula
    $result
    if($LASTEXITCODE -or $result -notcontains 'FORMULA solo=14000000 host=14000000') {throw 'Formula mismatch.'}
    if([IO.File]::ReadAllText($source) -cne $original){throw 'Production source changed.'}
} finally {Pop-Location}
