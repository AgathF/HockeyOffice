# Windows PowerShell 7. Only for the two named RC13 test copies in an isolated profile.
param([Parameter(Mandatory)][string]$Root)
$ErrorActionPreference='Stop'
if(!(Test-Path -LiteralPath (Join-Path $Root 'RC13-TEST-ONLY') -PathType Leaf)){throw 'Missing test marker'}
$files=@{}
function Read-RC13Xml($Zip,$Entry){
    $s=$Zip.GetEntry($Entry).Open()
    try{[Xml.Linq.XDocument]::Load($s)}finally{$s.Dispose()}
}
foreach($slot in Get-ChildItem (Join-Path $Root 'profile\HockeyOfficePrototype\v0.10\club-0-careers') -Filter 'save-*.xml' -File){
    $zip=[IO.Compression.ZipFile]::OpenRead($slot.FullName)
    try{
        $preview=(Read-RC13Xml $zip 'preview.xml').Root
        $name=$preview.Element('SaveLabel').Value
        if($name -notin 'SaveCheck13','SaveChecked13'){continue}
        if($files.ContainsKey($name) -or $preview.Element('Day').Value -ne '35' -or
            $preview.Element('Club').Value -ne '0'){throw 'Expected two unique SKA day 35 copies'}
        $files[$name]=(Read-RC13Xml $zip 'career.xml').Root
    }finally{$zip.Dispose()}
}
if($files.Count -ne 2){throw 'Missing copies'}
# Compare the actual XML strings written by the two successive saves. Include player identity and order.
function Get-RC13Values($doc,$field){
    foreach($p in $doc.Descendants([Xml.Linq.XName]'Player')){
        $id=$p.Element('Id').Value
        $key=$p.Parent.Name.LocalName+'/'+$id
        if($field -in 'Acute','Rust'){
            foreach($node in $p.Descendants()){
                $a=$node.Attribute($field)
                if($null -eq $a){continue}
                "$key/$($a.Parent.Name.LocalName)=$($a.Value)"
            }
        }else{
            $item=$p.Element($field)
            if($null -ne $item){"$key=$($item.Value)"}
        }
    }
}
foreach($field in 'Morale','Fatigue','Rhythm','PracticeProgress','MinutesCredit','Rust','Acute'){
    $x=@(Get-RC13Values $files.SaveCheck13 $field)
    $y=@(Get-RC13Values $files.SaveChecked13 $field)
    if(!$x.Count -or $x.Count -ne $y.Count){throw "$field length mismatch"}
    for($i=0;$i -lt $x.Count;$i++){if($x[$i] -cne $y[$i]){throw "$field mismatch at $i"}}
    "$field equal $($x.Count)"
}
