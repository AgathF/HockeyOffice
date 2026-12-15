[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Root,[switch]$CreateNavigation,[switch]$HashDuplicates)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Core.ps1')
Initialize-Organization $Root
$stamp=[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'-'+[guid]::NewGuid().ToString('N').Substring(0,6)
$out=Join-Path $script:OrgRoot ('Docs/Organization/LocalAudit-'+$stamp)
Ensure-Directory $out
$git=Get-Command git.exe -ErrorAction SilentlyContinue
if (!$git) { $git=Get-Command git -ErrorAction SilentlyContinue }
function Relative([string]$Path) { return $Path.Substring($script:OrgRoot.TrimEnd('\','/').Length).TrimStart('\','/') }
function Category($Item,[string]$Branch) {
    if ($Item.PSIsContainer -and $Item.Name -match '^Work-042-RC1$') { return 'Development' }
    if (!$Item.PSIsContainer -and $Item.Extension -in @('.zip','.7z','.rar','.bundle','.mp3','.png','.gif','.jpg')) { return 'Archive' }
    if ($Item.Name -match '^G1-|^Temp-|^CompactTests|^RollingTests|^FirstSeason') { return 'Tests' }
    if ($Item.Name -match '^work\d|^work(Badges|Body|Music|OST)|^LobbyRock|^UI-Positions|^HockeyOffice-V1') { return 'Experiments' }
    if ($Item.Name -match '^Data-|^Plan-|^G3-|^KHL_|^HockeyOffice-Audit') { return 'Research' }
    if ($Branch -match '^research/' -or $Item.Name -match '(?i)research|исследован|G4-Pay|FirstSeason|G31-start') { return 'Research' }
    if ($Branch -match '^experiment/|^feature/') { return 'Experiments' }
    if ($Item.Name -match '(?i)^Next-|^Prompts|^Docs|\.md$|\.pdf$|\.docx?$') { return 'Docs' }
    if ($Item.Name -match '(?i)Test|IP-Check|Logs|Checks') { return 'Tests' }

    if ($Item.Name -match '(?i)archive|архив') { return 'Archive' }
    if ($Item.Name -match '^GitSync') { return 'Archive' }
    if (!$Item.PSIsContainer -and $Item.Extension -in @('.html','.md','.txt','.csv')) { return 'Docs' }
    if ($Item.Name -match '(?i)^Work-|HockeyOffice' -or $Branch) { return 'Development' }
    if ($Item.Extension -in @('.ps1','.cmd','.bat','.py')) { return 'Tools' }
    return 'Archive'
}
$rows=New-Object 'System.Collections.Generic.List[object]'
$files=New-Object 'System.Collections.Generic.List[object]'
$deps=New-Object 'System.Collections.Generic.List[object]'
$excluded=@('Game','Development','Experiments','Research','Archive','Docs','Tests','Tools')
$items=@(Get-ChildItem -LiteralPath $script:OrgRoot -Force)
# Nested verification repos would be missed by a top-level or delivery-only scan.
foreach($extra in 'work028\clone-verification','work029\github028','work029\github029','GitSync-0414\bundle-work\smoke'){
    $d=Join-Path $script:OrgRoot $extra
    if(Test-Path -LiteralPath "$d\.git"){Assert-PlainPath $d; $items+=Get-Item -LiteralPath $d}
}
foreach ($item in $items) {
    if ($item.Name -eq 'НАЧАТЬ ЗДЕСЬ.md' -or $item.Name -in $excluded -or $item.Name -eq '.git' -or $item.Extension -ieq '.lnk') { continue }
    $reparse=[bool]($item.Attributes -band [IO.FileAttributes]::ReparsePoint)
    $branch=''; $head=''; $common=''; $worktrees=''; $gitKind=''; $note=''
    if ($reparse) { $note='Reparse point: not traversed' }
    elseif ($item.PSIsContainer -and (Test-Path -LiteralPath (Join-Path $item.FullName '.git'))) {
        $gitKind=if ((Get-Item -LiteralPath (Join-Path $item.FullName '.git') -Force).PSIsContainer) { 'repository' } else { 'linked-worktree' }
        if ($git) {
            $head=(& $git.Source --no-optional-locks -C $item.FullName rev-parse HEAD 2>$null | Select-Object -First 1)
            $branch=(& $git.Source --no-optional-locks -C $item.FullName rev-parse --abbrev-ref HEAD 2>$null | Select-Object -First 1)
            $common=(& $git.Source --no-optional-locks -C $item.FullName rev-parse --git-common-dir 2>$null | Select-Object -First 1)
            $worktrees=((& $git.Source --no-optional-locks -C $item.FullName worktree list --porcelain 2>$null) -join ' | ')
        }
    }
    if ($item.Name -eq 'Work-042-RC1') { $note='Active RC1: Git metadata only' }
    $cat=if ($item.DirectoryName -eq $null -and (Relative $item.FullName) -match '[\\/]'){'Archive'}else{Category $item $branch}
    $rows.Add([pscustomobject]@{path=(Relative $item.FullName);category=$cat;directory=$item.PSIsContainer;
        size=if($item.PSIsContainer){$null}else{$item.Length};lastWriteUtc=$item.LastWriteTimeUtc.ToString('o');
        gitKind=$gitKind;branch=$branch;sha=$head;gitCommonDir=$common;worktrees=$worktrees;note=$note})
    $scan=@()
    if ($reparse) { continue }
    if (!$item.PSIsContainer) { $scan=@($item) }
    elseif (!$reparse -and $item.Name -ne 'Work-042-RC1') {
        foreach ($sub in @('','artifacts','artifacts/delivery','tools','scripts','opening','Recheck','src')) {
            $dir=if ($sub) { Join-Path $item.FullName $sub } else { $item.FullName }
            if (Test-Path -LiteralPath $dir -PathType Container) {
                try { Assert-PlainPath $dir; $scan+=@(Get-ChildItem -LiteralPath $dir -File -Force -ErrorAction Stop) }
                catch { $deps.Add([pscustomobject]@{path=(Relative $dir);kind='not-scanned';reference=$_.Exception.Message}) }
            }
        }
    }
    foreach ($file in $scan) {
        if ($file.Extension -in @('.zip','.7z','.rar','.bundle') -or $file.Name -match '(?i)sha256|manifest') {
            $kind=if($file.Name -match '(?i)windows'){'Windows delivery'}elseif($file.Name -match '(?i)source'){'Source delivery'}else{'Archive/manifest'}
            $files.Add([pscustomobject]@{path=(Relative $file.FullName);name=$file.Name;kind=$kind;size=$file.Length;
                lastWriteUtc=$file.LastWriteTimeUtc.ToString('o');sha256='';duplicate=''})
        }
    }
    foreach ($file in $scan) {
        if ($file.Extension -notin '.ps1','.cmd','.bat','.py','.csproj','.sln','.psm1','.mjs','.js' -or $file.Length -gt 2MB -or
            ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) { continue }
        try {
            $line=0
            foreach($t in [IO.File]::ReadLines($file.FullName)){
                $line++
                foreach($m in [regex]::Matches($t,'(?i)(?<![a-z0-9])(?:[A-Z]:[\\/](?![\\/])|(?:\.\.[\\/])+)(?:Program Files \(x86\)[\\/])?[A-Z0-9_$./\\-]*')){
                    $kind=if($m.Value -match '^[A-Za-z]:'){'absolute'}else{'relative'}
                    $deps.Add([pscustomobject]@{path=(Relative $file.FullName);kind=$kind;reference=("$line "+$m.Value)})
                }
            }
        } catch { $deps.Add([pscustomobject]@{path=(Relative $file.FullName);kind='not-scanned';reference=$_.Exception.Message}) }
    }
    if ($item.Name -eq 'Research-G4-Pay'){
        foreach($row in Import-Csv -LiteralPath (Join-Path $item.FullName 'input-hashes.csv')){
            if ($row.path -like '..*'){
                $deps.Add([pscustomobject]@{path='Research-G4-Pay\input-hashes.csv';kind='pinned dependency';reference=$row.path})
            }
        }
    }
}
$groups=@($files | Where-Object { $_.name -match '\.(zip|7z|rar|bundle)$' } | Group-Object -Property size | Where-Object Count -gt 1)
$hashBudget=36
foreach ($group in $groups) {
    foreach ($f in $group.Group) {
        $f.duplicate='possible same size'
        if ($HashDuplicates -and $f.size -le 500MB -and $hashBudget -gt 0) {
            try { $f.sha256=(Get-FileHash -LiteralPath (Join-Path $script:OrgRoot $f.path)).Hash; $hashBudget-- }
            catch { $f.duplicate='hash unavailable' }
        }
    }
    foreach($entry in $group.Group){if($entry.sha256){$entry.duplicate='size match only'}}
    foreach ($same in @($group.Group | Where-Object sha256 | Group-Object sha256 | Where-Object Count -gt 1)) {
        foreach ($f in $same.Group) { $f.duplicate='confirmed matching SHA-256' }
    }
}
$rows | Export-Csv -LiteralPath (Join-Path $out 'locations.csv') -Encoding UTF8 -NoTypeInformation
$files | Export-Csv -LiteralPath (Join-Path $out 'archives.csv') -Encoding UTF8 -NoTypeInformation
$deps | Export-Csv -LiteralPath (Join-Path $out 'path-references.csv') -Encoding UTF8 -NoTypeInformation
[IO.File]::WriteAllText((Join-Path $out 'README.md'),
    ("# Local inventory — $stamp" + [Environment]::NewLine + 'Read-only metadata, top level plus artifacts/delivery and script directories. RC1 skipped internally. No archive extracted. Duplicate candidates are not deletion recommendations. All CSV files are LOCAL ONLY; never commit them. Path references are a sample. Confirm paths before moving anything.'),
    (New-Object Text.UTF8Encoding($true)))
if ($CreateNavigation) {
    $shell=New-Object -ComObject WScript.Shell
    foreach ($row in $rows) {
        if ((!$row.directory -and $row.category -ne 'Archive') -or $row.note -like 'Reparse*' -or $row.path -like 'Temp-*') { continue }
        $category=Join-Path $script:OrgRoot $row.category
        Ensure-Directory $category
        $target=Join-Path $script:OrgRoot $row.path
        $link=Join-Path $category (($row.path -replace '[\\/]',' - ')+'.lnk')
        Assert-PlainPath $link
        if (Test-Path -LiteralPath $link) { continue }
        $s=$shell.CreateShortcut($link)
        $s.TargetPath=$target
        $s.WorkingDirectory=$script:OrgRoot
        $s.Save()
    }
}
Write-Host "Local inventory: $out"

function Escape-Html([string]$Text){[Net.WebUtility]::HtmlEncode($Text)}
$html=[Text.StringBuilder]::new()
[void]$html.AppendLine('<!doctype html><html lang="ru"><meta charset="utf-8"><title>HockeyOffice · Каталоги</title><style>body{font:16px Segoe UI,sans-serif;background:#eff5f7;color:#163e55;margin:32px auto;width:90%;max-width:1100px}nav{line-height:2}a{color:#00617e;text-decoration:none}a:hover{text-decoration:underline}table{width:100%;border-collapse:collapse;background:white}td{padding:8px 14px;border-bottom:1px solid #e3edf1;overflow-wrap:anywhere}td:first-child{width:44%}td:last-child{width:15%}h2{border-left:6px solid #1ba88e;padding-left:10px}</style><h1>HockeyOffice · Каталоги</h1><p>Папки и файлы остались на прежних местах. Для запуска игры используйте корневой ярлык «Запустить HockeyOffice».</p><nav>')
foreach($key in $excluded){
    [void]$html.AppendLine("<a href='#$key'>$key</a> &nbsp; ")
}
[void]$html.AppendLine('</nav><p><a href="locations.csv">Все пути</a> · <a href="archives.csv">Поставки и дубликаты</a> · <a href="path-references.csv">Зависимости</a></p>')
foreach($key in $excluded){
    $url=([Uri](Join-Path $script:OrgRoot $key)).AbsoluteUri
    [void]$html.AppendLine("<h2 id='$key'><a href='$url/'>$key</a></h2><table>")
    if ($key -eq 'Game'){
        [void]$html.AppendLine("<tr><td><a href='$url/versions.json'>Реестр версий</a></td><td>Быстрый запуск и профили</td></tr>")
    } elseif ($key -eq 'Tools'){
        [void]$html.AppendLine("<tr><td><a href='../'>Документация лаунчера</a></td><td>Установка и проверки</td></tr>")
    }
    foreach ($row in $rows | Where-Object category -eq $key | Sort-Object path){
        if($row.note -like 'Reparse*'){continue}
        $name=Escape-Html $row.path
        $link=Escape-Html (([uri](Join-Path $script:OrgRoot $row.path)).AbsoluteUri)
        if($row.directory){$link+='/'}
        $detail=Escape-Html ($row.branch+' '+$row.gitKind)
        $sha=if($row.sha){$row.sha.Substring(0,10)}else{''}
        [void]$html.AppendLine("<tr><td><a href='$link'>$name</a></td><td>$detail</td><td>$sha</td></tr>")
    }
    [void]$html.AppendLine('</table><a href="#">Наверх</a>')
}
[IO.File]::WriteAllText((Join-Path $out 'Index.html'),$html.ToString(),[Text.Encoding]::UTF8)
if($CreateNavigation) {
    $index=Join-Path $script:OrgRoot 'Docs/Каталоги проекта.lnk'
    Assert-PlainPath $index
    $s=$shell.CreateShortcut($index)
    if(!(Test-Path -LiteralPath $index) -or $s.TargetPath -like "$script:OrgRoot\Docs\Organization\LocalAudit-*\Index.html"){
        $s.TargetPath=Join-Path $out 'Index.html'
        $s.WorkingDirectory=$out
        $s.Save()
    }
}
