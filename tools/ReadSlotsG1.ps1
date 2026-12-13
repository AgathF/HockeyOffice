param([Parameter(Mandatory)][string]$Reader,[Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$readerPath = (Resolve-Path $Reader).Path
$dir = (Resolve-Path $Folder).Path
$append=$false
$years=@(Import-Csv "$dir/seasons.csv" -Delimiter ';' -Encoding UTF8)
if(!$years.Count){throw 'No finished seasons'}
foreach($row in $years){
    $slot=if($row.Year -eq $years[-1].Year){'season.xml'}else{"year-$($row.Year).xml"}
    if(!(Test-Path -LiteralPath "$dir/$slot")){throw 'Missing checkpoint. Use the keepSlots=true option.'}
    & $readerPath $dir $slot $append.ToString()
    if($LASTEXITCODE){throw "Read failed $slot"}
    $append=$true
    Write-Host "Verified $dir $slot"
}
