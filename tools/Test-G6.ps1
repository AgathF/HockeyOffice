[CmdletBinding()]
param([string]$Game = "$PSScriptRoot\..\artifacts\windows\HockeyOffice.exe",
      [string]$Output = "$PSScriptRoot\..\artifacts\g6-check")
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -ne 'Desktop') { throw 'Use Windows PowerShell 5.1 -STA for .NET Framework.' }
$path = (Resolve-Path -LiteralPath $Game).Path
$out = [IO.Directory]::CreateDirectory($Output).FullName
trap { Write-Host $_.ScriptStackTrace; Write-Host $_.Exception.ToString(); break }
$env:HOCKEY_OPENING31=$null
$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory((Join-Path $out 'scratch')).FullName
$env:TEMP=$env:TMP=$env:HOCKEY_HOME
Set-Location -LiteralPath ([IO.Path]::GetDirectoryName($path))
[Environment]::CurrentDirectory=$PWD.Path
Add-Type -AssemblyName System.Windows.Forms,System.Drawing
[Windows.Forms.Application]::EnableVisualStyles()
[Windows.Forms.Application]::SetUnhandledExceptionMode([Windows.Forms.UnhandledExceptionMode]::ThrowException)
$asm=[Reflection.Assembly]::LoadFrom($path)
$flags=[Reflection.BindingFlags]'Public,NonPublic,Instance'
function Invoke-HockeyMember($obj,[string]$name,[object[]]$values=@()) {
    $method=$obj.GetType().GetMethod($name,$flags)
    if (!$method) { throw "Missing $name" }
    for ($i=0;$i -lt $values.Length;$i++) {
        if ($null -ne $values[$i]) { $values[$i]=$values[$i].PSObject.BaseObject }
    }
    $result=$method.Invoke($obj,$values)
    return $result
}
function Confirm-Commercial($valid,[string]$what) {
    if (!$valid) { throw $what }
    "OK $what"
}
$careerType=$asm.GetType('HockeyOffice.Career',$true)
$factory=$careerType.GetMethod('New',[Reflection.BindingFlags]'Static,Public')
$c=$factory.Invoke($null,[object[]]@([int]0))
$a=$c.Accounts[0]
$book=$a.Retail6
$book.AutoStock=$false
$book.DelegatePrices=$false
$book.DelegateDeals=$false
$start=Invoke-HockeyMember $c Money @(0)
$count=$a.Journal.Count
$quote=@(Invoke-HockeyMember $c Offers6 @(0))
foreach ($slot in 0..3) {
    $offer=$quote | Where-Object Slot -eq $slot | Select-Object -First 1
    [void](Invoke-HockeyMember $c Sign6 @(0,$offer))
}
[void](Invoke-HockeyMember $c Sign6 @(0,$quote[0]))
Confirm-Commercial ($book.Deals.Count -eq 4 -and $a.Journal.Count -eq $count) '4 distinct placements, no signing cash'
$item=$book.Items | Where-Object Kind -eq 0 | Select-Object -First 1
[void](Invoke-HockeyMember $c Order6 @(0,$item,400))
Confirm-Commercial ($item.Stock -eq 400 -and (Invoke-HockeyMember $c Money @(0)) -eq $start-400*1580) 'single inventory payment'
$c.Day=30
[void](Invoke-HockeyMember $c FinanceDay)
$first=$a.Journal.Count
[void](Invoke-HockeyMember $c FinanceDay)
$monthly=[long](($book.Deals|Measure-Object Annual -Sum).Sum/12)
$paid=[long](($a.Journal|Measure-Object Partners -Sum).Sum)
Confirm-Commercial ($paid -eq $monthly -and $first -eq $a.Journal.Count) 'one monthly sponsor transfer and no duplicate week'
$c.Day=31
$m=[HockeyOffice.PeriodGame]::new()
$m.Home=0
$m.Away=1
$m.Day=31
$m.Period=3
$m.Stage=1
$m.Score=[int[]]@(1,2)
$before=Invoke-HockeyMember $c Money @(0)
$old=$item.Stock
[void](Invoke-HockeyMember $c SettleGate @($m))
$receipt=$a.Journal[$a.Journal.Count-1]
$ending=Invoke-HockeyMember $c Money @(0)
[void](Invoke-HockeyMember $c SettleGate @($m))
Confirm-Commercial ($receipt.Crowd -gt 0 -and $receipt.Partners -eq 0 -and $receipt.Merch -gt 0 -and $ending-$before -eq $receipt.Net) 'gate, stock sales and no legacy arena ad'
Confirm-Commercial ($receipt.Detail6.GoodsCost -eq ($old-$item.Stock)*1580 -and $item.Stock -eq 400-$item.Sold -and $first+1 -eq $a.Journal.Count) 'stock reconciled, same game ignored'
$expected=$receipt.Tickets+$receipt.Food+$receipt.Drinks+$receipt.Merch+$receipt.Parking-$receipt.Settlement-$receipt.Rent-540000-$receipt.Capacity*130-$receipt.Crowd*76-$receipt.Detail6.FoodCost-$receipt.Detail6.DrinkCost-$receipt.Detail6.ParkCost-$a.Shops*45000
Confirm-Commercial ($expected -eq $receipt.Net) 'no second debit for sold goods'
$ledger=[long](($a.Journal|Select-Object -Skip $count|Measure-Object Net -Sum).Sum)
Confirm-Commercial ($ending -eq $start+$ledger -and (Invoke-HockeyMember $c Money @(0)) -eq $ending) 'cash delta equals ledger sum'
"PASS start=$start end=$ending delta=$ledger monthly=$monthly tickets=$($receipt.Tickets) goods=$($receipt.Merch) cogs=$($receipt.Detail6.GoodsCost) stock=$($item.Stock)"
$view=[Activator]::CreateInstance($asm.GetType('HockeyOffice.DeskState6'),$true)
$ctor=$asm.GetType('HockeyOffice.CommerceDesk6').GetConstructors($flags)[0]
$panel=$ctor.Invoke([object[]]@($c.PSObject.BaseObject,$view.PSObject.BaseObject,$null))
$form=[Windows.Forms.Form]::new()
try {
    $form.StartPosition='Manual'
    $form.Location=New-Object Drawing.Point -ArgumentList -2800,-2000
    $form.ShowInTaskbar=$false
    $form.ClientSize=New-Object Drawing.Size -ArgumentList 1220,860
    $form.Controls.Add($panel)
    $form.Show()
    foreach ($n in 0..4) {
        [void](Invoke-HockeyMember $panel ShowPage6 @($n))
        [Windows.Forms.Application]::DoEvents()
        $bitmap=New-Object Drawing.Bitmap -ArgumentList $panel.Width,$panel.Height
        try {
            $panel.DrawToBitmap($bitmap,$panel.ClientRectangle)
            $bitmap.Save((Join-Path $out "G6-$n.png"),[Drawing.Imaging.ImageFormat]::Png)
        } finally { $bitmap.Dispose() }
    }
    Confirm-Commercial ($ending -eq (Invoke-HockeyMember $c Money @(0)) -and $first+1 -eq $a.Journal.Count) 'previews do not change cash or post transactions'
} finally { $form.Dispose() }
