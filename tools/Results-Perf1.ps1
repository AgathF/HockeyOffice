#requires -Version 7.2
# Export only selected numerical observations. Inputs are CSV produced by the study.
[CmdletBinding()]
param([string]$Directory='artifacts/perf1',[string]$OutDirectory='artifacts/perf1/results')
$ErrorActionPreference='Stop'
$null=New-Item -ItemType Directory -Force $OutDirectory
function Read-Values1([string[]]$Names) {
    $data=@{}
    foreach($name in $Names) {
        foreach($row in Import-Csv "$Directory/$name.csv") {
            if($row.value -notmatch '^-?\d+(\.\d+)?$'){ throw "Invalid number in $name" }
            if(!$data.ContainsKey($row.metric)){$data[$row.metric]=@()}
            $data[$row.metric]+=[double]$row.value
        }
    }
    if(!$data.Count){throw 'Empty series'}
    return $data
}
function Get-Median1($Values) {
    if($null -eq $Values){return}
    $v=@($Values|Sort-Object)
    $k=$v.Count -shr 1
    if($v.Count%2){return $v[$k]}
    return [math]::Round(($v[$k-1]+$v[$k])/2,4)
}
function Get-Sum1($Values) { [double]($Values | Measure-Object -Sum).Sum }
function Write-Table1($Rows,$Name) {
    $Rows|ConvertTo-Csv -NoTypeInformation -UseQuotes AsNeeded|Set-Content "$OutDirectory/$Name.csv" -Encoding utf8NoBOM
}
$culture=[Threading.Thread]::CurrentThread.CurrentCulture
try {
    [Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
    $growth=foreach($d in 0,365,731,1096,1461,1826){
        $parts=@{}
        $size=0L
        $total=0L
        foreach($r in Import-Csv "$Directory/part$d.csv") {
            $parts[$r.part]=$r
            if($r.part.StartsWith('zip/')){$size+=[long]$r.packed_bytes}
            if($r.part.StartsWith('top/')){$total+=[long]$r.raw_bytes}
        }
        if($total -ne [long]$parts['zip/career.xml'].raw_bytes){throw "XML $d"}
        $io=@{}
        if($d -ne 731){
            $io=Read-Values1 "io$d"
            if($size -ne $io.slot[0]){throw "ZIP $d"}
        }
        [pscustomobject]@{
            day=$d; file_B=$size; xml_B=$total; xml_zip_B=[long]$parts['zip/career.xml'].packed_bytes
            sheets_B=[long]$parts['zip/sheets.bin'].packed_bytes; results_B=[long]$parts['zip/results.bin'].packed_bytes
            entries=[int]$parts['detail/ClubEntry'].count; stock=[int]$parts['detail/StockEntry'].count
            entries_xml_B=[long]$parts['detail/ClubEntry'].raw_bytes; entries_deflate_B=[long]$parts['detail/ClubEntry'].packed_bytes
            stock_deflate_B=[long]$parts['detail/StockEntry'].packed_bytes
            vhl=[int]$parts['detail/Sheet24'].count; mhl=[int]$parts['detail/Sheet82'].count
            players_deflate_B=[long]$parts['top/Players'].packed_bytes
            write_ms=Get-Median1 $io.write; read_ms=Get-Median1 $io.read; first_ms=Get-Median1 $io.first
            live_B=Get-Median1 $io['loaded.live']; working_B=Get-Median1 $io['loaded.working']
        }
    }
    Write-Table1 $growth growth
    $days=foreach($d in '0','1096','1826','K60','K1366','K1426'){
        $trace=Read-Values1 "trace$d"
        $plain=Read-Values1 "days$d"
        $pair=Read-Values1 @("allocpair$d","allocreverse$d")
        if($plain.advance.Count -ne 7 -or $pair.reference.Count -ne 14 -or $pair.indexed.Count -ne 14 -or
            ($pair.equalSlot -join '') -ne '11'){throw "Days $d"}
        $market=0
        foreach($key in 'SubmitComputerResponses','ResolveAgents','RunMarketDay','MarketDay62','InternationalAi85','NhlMarketDay82','ResolveInternational85'){
            $market+=Get-Sum1 $trace["advance/$key"]
        }
        $time=Get-Sum1 $trace.advance
        [pscustomobject]@{
            sample=$d; date=([datetime]'2026-08-01').AddDays($plain.day[0]).ToString('yyyy-MM-dd')
            games_delta=Get-Sum1 $plain.gamesDelta; mean_ms=[math]::Round((Get-Sum1 $plain.advance)/7,2)
            median_ms=Get-Median1 $plain.advance; max_ms=($plain.advance|Measure-Object -Maximum).Maximum
            market_pct=[math]::Round(100*$market/$time,2)
            international_pct=[math]::Round(100*(Get-Sum1 $trace['advance/InternationalAi85'])/$time,2)
            eligible_calls=Get-Sum1 $trace['advance/Eligible17.calls']
            history=$pair.decisions[0]
            reference_ms=[math]::Round((Get-Sum1 $pair.reference)/14,2)
            indexed_ms=[math]::Round((Get-Sum1 $pair.indexed)/14,2)
            reference_alloc_B=[math]::Round((Get-Sum1 $pair['reference.allocated'])/14)
            indexed_alloc_B=[math]::Round((Get-Sum1 $pair['indexed.allocated'])/14)
            matching_pairs=Get-Sum1 $pair.equalSlot
        }
    }
    Write-Table1 $days days
    $policies=foreach($d in '1826','K1366'){
        $measure=Read-Values1 "retention$d"
        if($measure.roundtrip[0] -ne 1){throw "Retention $d"}
        foreach($key in 'full','stock','seasonPlusFive','five','both','months','year','season','trailing','twoSeasons'){
            [pscustomobject]@{
                sample=$d; policy=$key; journal_rows=$measure["$key.rows"][0]
                stock_rows=$measure["$key.stock"][0]; vhl=$measure["$key.vhl"][0]; mhl=$measure["$key.mhl"][0]
                file_B=$measure["$key.size"][0]; failed_ledger_check=Get-Median1 $measure["$key.invalid"]
            }
        }
    }
    Write-Table1 $policies retention
    $samples=[ordered]@{
        ab_full=@('ab1','ab4'); ab_reduced=@('ab2','ab3'); ui0='ui0'; ui1826='ui1826'
        stock_only='ioStock1826'; control='control1826'; ledger='ledger1826'; trace_io='tio1826'; trace_ui='tui1826'
    }
    $trials=foreach($name in $samples.Keys){
        $data=Read-Values1 $samples[$name]
        if($name -like 'ab*' -and $data.write.Count -ne 6){throw "AB $name"}
        foreach($prefix in 'filter','type','erase','grid'){
            if($data.ContainsKey($prefix+'1')){ $data[$prefix]=$data[$prefix+'1']+$data[$prefix+'2']+$data[$prefix+'3'] }
        }
        foreach($metric in ('first slot loaded.live loaded.working write read write.allocated read.allocated after.live after.peakWorking '+
            'startup free.rows selectFree filter type erase all grid grid.rows resume switched.peakWorking step commitDay '+
            'readWarmBytes inflate xmlNull xmlFastest bytesFastest xmlOptimal bytesOptimal '+
            'xml.encode xml.decode split.encode split.decode reuse.encode reuse.decode split.total split.ledger '+
            'write/packGameName read/readGameName read/ReadResults read/RestoreCalendar write/Validate65 read/Validate65 '+
            'resume/Write.calls resume/Read.calls resume/Write resume/Read resume/Activate commitDay/Write').Split(' ')){
            $v=$data[$metric]
            if($null -eq $v){continue}
            [pscustomobject]@{
                sample=$name; metric=$metric; n=$v.Count; minimum=($v|Measure-Object -Minimum).Minimum
                median=Get-Median1 $v; maximum=($v|Measure-Object -Maximum).Maximum
            }
        }
    }
    Write-Table1 $trials trials
    $evidence=foreach($name in 'kinds1826','box1826','onlyStock1826','sheets1826',
        'retainPair1826','retainPairK1366','retainPairK60','blocks1096','blocks1826',
        'heap0','heap1096','heap1826','ledger1826'){
        $rows=Import-Csv "$Directory/$name.csv"
        $selected=@($rows|Where-Object metric -match '^(kind\.\w+|stockRecent|stockClubs|vhlForfeit|vhlMissingNormal|checked|box\w+|(daily|historicSeasons|mhl|vhl|before|end)\.\w+|equalSlot|days|whole|same|newTotal|sameBytes|loaded\.live|noJournals\.live|fieldsEqual)$')
        if(!$selected.Count -or ($name -like 'retainPair*' -and !($selected|Where-Object metric -eq 'equalSlot'))){
            throw "Check $name"
        }
        foreach($row in $selected){
            if($row.unit -notin 'count','bytes','bool' -or $row.value -notmatch '^\d+$' -or
                ($row.unit -eq 'bool' -and $row.value -ne '1')){throw "Failed $name"}
            [pscustomobject]@{sample=$name; metric=$row.metric; value=[long]$row.value; unit=$row.unit}
        }
    }
    Write-Table1 $evidence evidence
} finally { [Threading.Thread]::CurrentThread.CurrentCulture=$culture }
