param([Parameter(Mandatory)][string]$WindowsZip,
    [string]$Compiler='C:\Program Files (x86)\Microsoft Visual Studio\2019\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe')
$ErrorActionPreference='Stop'
if((Get-FileHash -LiteralPath $WindowsZip).Hash -ne '4F3A30F60625C1A47354CB10F7C3D75FE97F2E17F2F7B1B5B85CA834C8301889'){throw 'Not the RC28 Windows ZIP'}
$bin=Join-Path $PWD 'artifacts/bin28'
if(Test-Path -LiteralPath $bin){throw "Use a fresh worktree, $bin already exists"}
[IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path -LiteralPath $WindowsZip).Path,$bin)
if((Get-FileHash "$bin/HockeyOffice.exe").Hash -ne '99530F0FA3ADE26845A03E5CD1AD13B3ED65B90D4307DE7AA9B26BCA4B401B8E'){throw 'RC28 required'}
foreach($tool in 'Run','Read','Probe','Bench'){
    & $Compiler /nologo /optimize+ /platform:x64 /langversion:latest "/r:$bin/HockeyOffice.exe" "/out:$bin/${tool}28.exe" "tools/Acceptance28/$tool.cs"
    if($LASTEXITCODE){throw "Compile $tool"}
}
