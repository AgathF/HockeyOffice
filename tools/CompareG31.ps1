[CmdletBinding()]
param([string]$Root='artifacts\control',[string]$Prefix='new')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
function Read-HockeyPart($Archive,$Name){
    $s=$Archive.GetEntry($Name).Open()
    $m=[IO.MemoryStream]::new()
    try { $s.CopyTo($m);return ,$m.ToArray() } finally { $s.Dispose();$m.Dispose() }
}
function Get-HockeyResults([byte[]]$Bytes){
    # HM43 -> HM44 changes the leading tag and the chained CRCs only.
    $reader=[IO.BinaryReader]::new([IO.MemoryStream]::new($Bytes))
    $output=[IO.MemoryStream]::new()
    try{
        $null=$reader.ReadUInt64()
        $count=$reader.ReadInt32()
        for($i=0;$i -lt $count;$i++){
            $y=$reader.ReadBytes(4); $output.Write($y,0,4)
            $len=$reader.ReadInt32();$null=$reader.ReadUInt32()
            $block=$reader.ReadBytes($len); $output.Write($block,0,$len)
        }
        $y=$reader.ReadBytes(4); $output.Write($y,0,4)
        $n=$reader.ReadInt32()
        for($i=0;$i -le $n;$i++){
            $len=$reader.ReadInt32();$null=$reader.ReadUInt32()
            $block=$reader.ReadBytes($len); $output.Write($block,0,$len)
        }
        if($reader.BaseStream.Position -ne $Bytes.Length){throw 'Unread data'}
        return ,$output.ToArray()
    }finally{$reader.Dispose();$output.Dispose()}
}
function Get-HockeyDigest($Path){
    $z=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Path))
    $sha=[Security.Cryptography.SHA256]::Create()
    try{
        $xml=[Text.Encoding]::UTF8.GetString((Read-HockeyPart $z 'career.xml'))
        $xml=$xml -creplace ' ProfileSchema31="1"','' -creplace '<(Profile31|Scan31) [^>]*/>',''
        $sheets=Read-HockeyPart $z 'sheets.bin'
        $sheets[3]=0
        $data=Get-HockeyResults (Read-HockeyPart $z 'results.bin')
        foreach($part in @([Text.Encoding]::UTF8.GetBytes($xml),$sheets,$data,(Read-HockeyPart $z 'preview.xml'))){
            [Convert]::ToBase64String($sha.ComputeHash($part))
        }
    }finally{$z.Dispose();$sha.Dispose()}
}
foreach($slot in 'solo.xml','live.xml','coop.hcoop'){
    foreach($stage in 'read','day'){
        $a=Get-HockeyDigest (Join-Path $Root "old-$slot.$stage")
        $b=Get-HockeyDigest (Join-Path $Root "$Prefix-$slot.$stage")
        for($i=0;$i -lt 4;$i++){if($a[$i] -cne $b[$i]){throw "Difference $slot $stage part $i"}}
        Write-Output "PASS $slot $stage career + sheets + results/coaches + preview $($a[0])"
    }
}
