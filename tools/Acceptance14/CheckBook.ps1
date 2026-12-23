# Verify the exported OOXML package without writing to it.
#requires -Version 7.2
param([Parameter(Mandatory)][string]$Book,[Parameter(Mandatory)][string]$Data)
$ErrorActionPreference='Stop'
$z=[System.IO.Compression.ZipFile]::OpenRead((Resolve-Path $Book))
function Get-ReportXml([string]$path){
    $e=$z.GetEntry($path)
    if (!$e){throw "Missing $path"}
    $s=[IO.StreamReader]::new($e.Open())
    try {return [xml]$s.ReadToEnd()} finally {$s.Dispose()}
}
try {
    $meta=Get-Content "$Data/totals.json" -Raw | ConvertFrom-Json
    $tabs=@('Приёмка','Клубы','Финансы','Сравнение','Лиги','НХЛ','Отказы','Кадры','Составы')
    $names=@('careers','risk','finance','comparison','leagues','north','denied','age','units')
    $xml=Get-ReportXml 'xl/workbook.xml'
    $got=@($xml.workbook.sheets.sheet | ForEach-Object {$_.name})
    if(($got -join '|') -cne ($tabs -join '|')){throw 'Wrong tabs'}
    if($z.Entries.FullName -match 'externalLinks|vbaProject|connections.xml'){throw 'External parts'}
    for($i=1;$i -le $tabs.Count;$i++){
        $ws=(Get-ReportXml "xl/worksheets/sheet$i.xml").worksheet
        $tbl=(Get-ReportXml "xl/tables/table$i.xml").table
        if($ws.sheetViews.sheetView.showGridLines -ne '0'){throw "Gridlines $i"}
        if($i -gt 1 -and $ws.sheetViews.sheetView.pane.ySplit -ne '5'){throw "Frozen rows $i"}
        $n=@(Import-Csv "$Data/$($names[$i-1]).csv").Count
        if($i -eq 6){$n+=@(Import-Csv "$Data/focusNhl.csv").Count}
        $ref=$tbl.GetAttribute('ref')
        if($ref -ne $tbl.autoFilter.ref -or [int]($ref.Split(':')[1] -replace '\D','') -ne $n+5){throw "Filter or coverage $i $ref $n"}
        if($ws.SelectNodes("//*[local-name()='c' and @t='e']").Count){throw "Excel error $i"}
        if($i -eq 1){
            $row=$n+6
            $map=@{E='seasons';F='days';G='matches';H='official';I='technical';J='points'}
            foreach($letter in $map.Keys){
                $cell=$ws.SelectSingleNode("//*[local-name()='c' and @r='$letter$row']")
                if(!$cell.f -or [double]$cell.v -ne $meta.($map[$letter])){throw "Calculated total $letter"}
            }
        }
        Write-Output "$($tabs[$i-1]) $ref $n"
    }
    Write-Output 'PASS workbook coverage, formulas, error scan, filters, panes, OOXML'
}finally{$z.Dispose()}
