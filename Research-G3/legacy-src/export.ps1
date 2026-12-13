param(
    [string]$Game = 'F:\KHL\HockeyOffice-Rolling\artifacts\windows\HockeyOffice.exe',
    [string]$OutputCsv = (Join-Path (Split-Path -Parent $PSScriptRoot) 'legacy.csv')
)
# Run from PowerShell 7 in a fresh process. No UI, saves, registry, persistent game settings or network.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$hash = (Get-FileHash -LiteralPath $Game -Algorithm SHA256).Hash
if ($hash -ne '5A8DE490B64CE4C8D7F662DFC370BED144CD0848F580CA3AB9E7A518E0FCBCE7') { throw 'Expected the original 0.41.3 Rolling assembly. Verify the input before comparing data.' }
$dll = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($Game))
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$start = $dll.GetType('HockeyOffice.Career').GetMethod('New', $flags)
$career = $start.Invoke($null, [object[]]@(0, 7341))
$pool = $dll.GetType('HockeyOffice.AgentData')
$rows = $pool.GetField('Rows',$flags).GetValue($null)
$create = $pool.GetMethod('Create',$flags)
function Convert-LegacyProfile($p,$origin,$day){
    if ($p.Attributes.Length -ne 6) {throw "Invalid attributes for $($p.Id)"}
    $league = switch ($origin) {
        'Players' { if ($p.Team -lt 0) {'FA'} else {'KHL'} }
        'Youth41' { 'MHL' }
        'Deferred' { 'FA' }
        default { 'VHL' }
    }
    $club = switch ($league) { 'MHL' {$p.JuniorClub41} 'VHL' {$p.AffiliateId} default {$p.Team} }
    [pscustomobject][ordered]@{
        id=$p.Id; name=$p.Name; birth=$p.BirthYear; club=$club; position=$p.Position; overall=$p.Overall;
        a0=$p.Attributes[0]; a1=$p.Attributes[1]; a2=$p.Attributes[2]; a3=$p.Attributes[3]; a4=$p.Attributes[4]; a5=$p.Attributes[5];
        leadership=$p.Leadership; discipline=$p.Discipline; teamwork=$p.Teamwork; faceoff=$p.FaceoffRating;
        natural_fitness=$p.NaturalFitness; hockey_sense=$p.HockeySense; ceiling=$p.Ceiling;
        league=$league; origin=$origin; day=$day; team=$p.Team; affiliate=$p.AffiliateId;
        contact=$p.Contact; roughness=$p.Roughness; fight=$p.FightTendency; peak_age=$p.PeakAge; height=$p.HeightCm; base_weight=$p.BaseWeightKg
    }
}
$records = @(
    foreach ($source in 'Players','Farm','Independent41','Youth41') {
        foreach ($player in $career.$source) { Convert-LegacyProfile $player $source 0 }
    }
    foreach ($entry in $rows.Values) {
        if ([int]$entry[13] -le 0) {continue}
        $argsForCreate = [object[]]::new(1)
        $argsForCreate[0]=$entry
        $future = $create.Invoke($null,$argsForCreate)
        Convert-LegacyProfile $future 'Deferred' ([int]$entry[13])
    }
)
$keys = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($record in $records) { if (!$keys.Add($record.id)) {throw "Duplicate $($record.id)"} }
# Ordinal sort to make the output independent of current culture.
$byId = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
foreach ($record in $records) {$byId.Add($record.id,$record)}
$sorted = [string[]]$byId.Keys
[Array]::Sort($sorted,[StringComparer]::Ordinal)
$csv = @($sorted | ForEach-Object {$byId[$_]} | ConvertTo-Csv -NoTypeInformation)
[IO.File]::WriteAllLines($OutputCsv,[string[]]$csv,[Text.UTF8Encoding]::new($false))
$records | Group-Object league,origin | Format-Table Name,Count
Get-FileHash -LiteralPath $OutputCsv -Algorithm SHA256


