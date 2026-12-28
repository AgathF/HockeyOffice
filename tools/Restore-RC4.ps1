#requires -Version 7.2
# Restore into an authorized source checkout from the owner's unpacked Windows RC4.
# Inspect managed resources as bytes only. Do not execute or load the game.
param([Parameter(Mandatory=$true)][string]$WindowsDirectory)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$game=(Get-Item -LiteralPath $WindowsDirectory).FullName
$version=(Get-Content -LiteralPath (Join-Path $game 'VERSION') -Raw).Trim()
$release42 = $version -in '0.42.0','0.42.1','0.42.2','0.42.3','0.42.4','0.42.5','0.42.6','0.42.7','0.42.8'
# RC14 through RC17 use the exact RC13 resource set. Verify all hashes and the embedded receipt.
if($release42 -or $version -match '^0\.42\.0-(?:rc18-(?:g9(?:[1-6]|-mammoth(?:-v2)?)|staff-v[23])|rc19-integration|rc20-integration|rc21-integration|rc22-integration|rc23-integration|rc24-integration|rc25-integration|rc26-integration|rc27-integration|rc28-integration|rc29-integration|rc30-integration|rc20-performance-v1)$'){$version='0.42.0-rc13-g43-save'}
if($version -in '0.42.0-rc14-windows','0.42.0-rc14-finance','0.42.0-rc14-nhl','0.42.0-rc14-integration','0.42.0-rc15-nhl','0.42.0-rc15-rosters','0.42.0-rc16-merge','0.42.0-rc16-integration','0.42.0-rc16-fund','0.42.0-rc17-ai','0.42.0-rc17-market-fix','0.42.0-rc17-club-ai-v2','0.42.0-rc18-finance','0.42.0-rc18-rosters','0.42.0-rc18-staff','0.42.0-rc18-integration'){$version='0.42.0-rc13-g43-save'}
if($version -notin '0.42.0-rc4-pretest','0.42.0-rc4-review','0.42.0-rc5-leagues','0.42.0-rc5-country','0.42.0-rc6-staff','0.42.0-rc7-skills','0.42.0-rc8-pretest','0.42.0-rc9-integration','0.42.0-rc10-integration','0.42.0-rc11-finance','0.42.0-rc11-data','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save') {throw 'Expected a compatible HockeyOffice Windows source of game data (see BUILD.md)'}
$hashes=[ordered]@{
    'PublicPositions32.csv'='27CC6FC799FD2846EE1E6963ABF0DD12926C8FB2C4AE27DE7E483730D0E233BA'
    'OpeningSides32.dat'='D84F99AB595B38D54359E75DEAE5177BE934B4EC2F2B45E47897E1EA12F83443'
    'Skills343.gz'='EDCC8732B36BFC4DAACC865F0C4C4472EEB225E562BCBD4B30BAB264718475B5'
    'History51.gz'='32D4EDCF96FA59EE5733E84C5D0405E0DDC36AB1450A373D4F04714E05247B1F'
    'Nhl82.dat'='5A07B43B7C1647BFC2130AF990E7E7A87D9B536A414B86AFB345CF465008CFDB'
    'Draft84.dat'='3B2DEDAA055907D1E7C41974A98DD307DA0DA7B74A9FE371C6EFC93D118B65C9'
}
$bytes=@{}
foreach($name in 'Skills343.gz','History51.gz','Nhl82.dat','Draft84.dat'){
    $bytes[$name]=[IO.File]::ReadAllBytes((Join-Path $game $name))
}
if(!$release42 -and $version -in '0.42.0-rc6-staff','0.42.0-rc7-skills','0.42.0-rc8-pretest','0.42.0-rc9-integration','0.42.0-rc10-integration','0.42.0-rc11-finance','0.42.0-rc11-data','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save'){
    $hashes['LegacyRC6.bin']='1B108E1462F005715BE2139365F8749E68013DAAAB9847F1FE5D03F324217117'
    $f=if($version -eq '0.42.0-rc6-staff'){'HockeyOffice.exe'}else{'LegacyRC6.bin'}
    $bytes['LegacyRC6.bin']=[IO.File]::ReadAllBytes((Join-Path $game $f))
}
if($version -in '0.42.0-rc7-skills','0.42.0-rc8-pretest','0.42.0-rc9-integration','0.42.0-rc10-integration','0.42.0-rc11-finance','0.42.0-rc11-data','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save'){
    $hashes['Skills344.gz']='fceca0420c340a797cb8a92edc937cd2f1d5efe65c0e6b63c9b4957352aa3c51'
    $bytes['Skills344.gz']=[IO.File]::ReadAllBytes((Join-Path $game 'Skills344.gz'))
}
if($version -in '0.42.0-rc8-pretest','0.42.0-rc9-integration','0.42.0-rc10-integration','0.42.0-rc11-finance','0.42.0-rc11-data','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save'){
    $hashes['OpeningRC8.dat']='97e93f81ec975f1a090456d26fc9d4f9ce234f48c358c95a47e2c5b54944b21b'
    $bytes['OpeningRC8.dat']=[IO.File]::ReadAllBytes((Join-Path $game 'OpeningRC8.dat'))
}
if($version -in '0.42.0-rc11-data','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save'){
    $hashes['Skills61.gz']='77c67f7aee6d1fd23746f98c490c7f5f2b9d69fff3f2e5909cb578f12b45b62f'
    $hashes['Opening11.dat']='0c1a02179cc71cdf41bbd606b404f840c0efc9fe611f192d9b284e805088a0ac'
    $hashes['Snapshots11.json']='f937a3a536ec78c2136f00b6e5877f972d64f0f630f127e6f4d1f5de40ea7eb2'
    foreach($name in 'Skills61.gz','Opening11.dat','Snapshots11.json') {
        $bytes[$name]=[IO.File]::ReadAllBytes((Join-Path $game $name))
    }
}
$stream=[IO.File]::OpenRead((Join-Path $game 'HockeyOffice.exe'))
try {
    $foundReceipt=$false
    $pe=[System.Reflection.PortableExecutable.PEReader]::new($stream)
    try {
        $meta=[System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        $area=$pe.GetSectionData($pe.PEHeaders.CorHeader.ResourcesDirectory.RelativeVirtualAddress)
        foreach($handle in $meta.ManifestResources) {
            $r=$meta.GetManifestResource($handle)
            $name=$meta.GetString($r.Name)
            if($name -eq 'Snapshots11.json' -and $hashes.Contains('Snapshots11.json')){
                $foundReceipt=$true
                $length=[BitConverter]::ToInt32([byte[]]$area.GetContent([int]$r.Offset,4),0)
                $embedded=[byte[]]$area.GetContent(([int]$r.Offset+4),$length)
                if([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($embedded)) -ne $hashes[$name]){throw 'Embedded receipt differs'}
            }
            if($name -notin 'PublicPositions32.csv','OpeningSides32.dat'){continue}
            $offset=[int]$r.Offset
            $len=[BitConverter]::ToInt32([byte[]]$area.GetContent($offset,4),0)
            $bytes[$name]=[byte[]]$area.GetContent(($offset+4),$len)
        }
    } finally { $pe.Dispose() }
} finally { $stream.Dispose() }
if($hashes.Contains('Snapshots11.json') -and !$foundReceipt){throw 'Missing embedded receipt'}
$plan=@{}
$optional=@{
    'Birth9.csv'='F811196E5ECE49E30EA046B02B17EC7767A936B947C388247736A4D1AB6F1892'
    'Birth21.csv'='7F539ECFF91A2BDBD256B6BCFED7D0CBFAE271C60311EF4B9E58D3459B83FB1B'
}
foreach($entry in $optional.GetEnumerator()){
    $file=Join-Path $game $entry.Key
    if(Test-Path -LiteralPath $file){
        if((Get-Item -LiteralPath $file).Length -gt 65536){throw "Unexpected size $file"}
        $hashes[$entry.Key]=$entry.Value
        $bytes[$entry.Key]=[IO.File]::ReadAllBytes($file)
    }
}
foreach($name in $hashes.Keys){
    if(!$bytes.ContainsKey($name) -or [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes[$name])) -ne $hashes[$name]) {
        throw "Unexpected or absent RC4 input $name"
    }
    $dest=if($name -eq 'PublicPositions32.csv'){Join-Path $root $name}else{Join-Path $root "artifacts/$name"}
    if(Test-Path -LiteralPath $dest) {
        if((Get-FileHash -LiteralPath $dest).Hash -ne $hashes[$name]){throw "Existing input differs. Use a clean source directory. $name"}
    } else { $plan[$name]=$dest }
}
[void][IO.Directory]::CreateDirectory((Join-Path $root 'artifacts'))
foreach($name in $plan.Keys){
    $out=[IO.File]::Open($plan[$name],[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
    try { $out.Write($bytes[$name],0,$bytes[$name].Length) } finally { $out.Dispose() }
    if((Get-FileHash -LiteralPath $plan[$name]).Hash -ne $hashes[$name]){throw "Write failed $name"}
}
Write-Output "PASS $($hashes.Count) inputs match. Restored $($plan.Count) missing files."
