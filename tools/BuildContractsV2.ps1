[CmdletBinding()]
param([string]$LocalRC1='F:\KHL\Work-042-RC1')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$required=@{
    'PublicPositions32.csv'='27CC6FC799FD2846EE1E6963ABF0DD12926C8FB2C4AE27DE7E483730D0E233BA'
    'artifacts\OpeningSides32.dat'='D84F99AB595B38D54359E75DEAE5177BE934B4EC2F2B45E47897E1EA12F83443'
}
[void][IO.Directory]::CreateDirectory((Join-Path $root 'artifacts'))
foreach ($item in $required.GetEnumerator()) {
    $target=Join-Path $root $item.Key
    if (!(Test-Path -LiteralPath $target)) {
        $source=Join-Path $LocalRC1 $item.Key
        if (!(Test-Path -LiteralPath $source) -or (Get-FileHash -LiteralPath $source).Hash -ne $item.Value) {
            throw "Нет проверенного ресурса RC1 $source"
        }
        [IO.File]::Copy($source,$target,$false)
    }
    if ((Get-FileHash -LiteralPath $target).Hash -ne $item.Value) { throw "Неверная версия $target" }
}
& (Join-Path $root 'build.ps1') -Package
$probe=Join-Path $root 'tests\ContractsRolesV2.ps1'
$legacy=Join-Path $LocalRC1 'artifacts\check\rc1.xml'
if (Test-Path -LiteralPath $legacy) { & $probe -OldSave $legacy }
else { & $probe }
$version=(Get-Content (Join-Path $root 'VERSION') -Raw).Trim()
Get-FileHash -LiteralPath (Join-Path $root "artifacts\HockeyOffice-Windows-$version.zip")
