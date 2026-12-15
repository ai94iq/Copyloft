<#
.SYNOPSIS
Fails when the new MSI ships a file at a lower version than the previous MSI.

.DESCRIPTION
Windows Installer keeps an installed file whose version is higher than the one in the upgrade
package, then RemoveExistingProducts deletes it with the old product, so the file goes missing.
This compares every versioned file present in both packages, keyed by its install path.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$Previous,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$Current
)
Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

function Invoke-Com($Target, [string]$Member, [string]$Kind, [object[]]$Arguments) {
    $Target.GetType().InvokeMember($Member, $Kind, $null, $Target, $Arguments)
}

function Get-Rows($Database, [string]$Query, [int]$Columns) {
    $view = Invoke-Com $Database 'OpenView' 'InvokeMethod' @($Query)
    Invoke-Com $view 'Execute' 'InvokeMethod' $null | Out-Null
    while ($record = Invoke-Com $view 'Fetch' 'InvokeMethod' $null) {
        , @(1..$Columns | ForEach-Object { Invoke-Com $record 'StringData' 'GetProperty' @([int]$_) })
    }
}

function Get-LongName([string]$Name) {
    $Name.Split('|')[-1]
}

function Get-DirectoryPaths($Database) {
    $parents = @{}
    foreach ($row in Get-Rows $Database 'SELECT Directory, Directory_Parent, DefaultDir FROM Directory' 3) {
        $parents[$row[0]] = @{ Parent = $row[1]; Name = Get-LongName ($row[2].Split(':')[0]) }
    }
    $paths = @{}
    foreach ($id in $parents.Keys) {
        $parts = @()
        $node = $id
        while ($node -and $parents.ContainsKey($node) -and $parts.Count -lt $parents.Count) {
            $parts = , $parents[$node].Name + $parts
            $node = $parents[$node].Parent
        }
        $paths[$id] = $parts -join '\'
    }
    $paths
}

function Get-FileVersions([string]$Path) {
    $installer = New-Object -ComObject WindowsInstaller.Installer
    $database = Invoke-Com $installer 'OpenDatabase' 'InvokeMethod' @((Resolve-Path $Path).Path, 0)
    $directories = Get-DirectoryPaths $database
    $components = @{}
    foreach ($row in Get-Rows $database 'SELECT Component, Directory_ FROM Component' 2) {
        $components[$row[0]] = $directories[$row[1]]
    }
    $versions = @{}
    foreach ($row in Get-Rows $database 'SELECT Component_, FileName, Version FROM File' 3) {
        if (-not $row[2]) { continue }
        $parsed = $null
        if (-not [version]::TryParse($row[2], [ref]$parsed)) {
            throw "Unreadable version '$($row[2])' for $(Get-LongName $row[1]) in $Path"
        }
        $versions["$($components[$row[0]])\$(Get-LongName $row[1])"] = $parsed
    }
    $versions
}

$before = Get-FileVersions $Previous
$after = Get-FileVersions $Current
$drops = @($after.Keys | Where-Object { $before.ContainsKey($_) -and $after[$_] -lt $before[$_] } | Sort-Object)
foreach ($file in $drops) {
    Write-Output "$($file -replace '\p{Cc}', '?') $($before[$file]) -> $($after[$file])"
}
if ($drops.Count -gt 0) {
    Write-Error "$($drops.Count) file(s) have a lower version than in $Previous; an upgrade would leave them missing."
}
Write-Output "No file version drops against $Previous ($($after.Count) versioned files checked)."
