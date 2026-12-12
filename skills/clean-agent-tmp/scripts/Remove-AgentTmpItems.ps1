#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('Codex', 'Pi', 'DSH', 'LocalTemp', 'DriveTmp', 'CodexSandboxLogs')]
    [string] $App,

    [Parameter(Mandatory)]
    [string[]] $RelativePath,

    [hashtable] $ExpectedSnapshots,

    [switch] $Apply
)

$ErrorActionPreference = 'Stop'
if ($Apply -and -not $ExpectedSnapshots) { throw 'Apply requires snapshots from preview.' }
if (-not $IsWindows) { throw 'This helper only supports Windows.' }
$profileDir = [Environment]::GetFolderPath('UserProfile')
if (-not [IO.Path]::IsPathFullyQualified($profileDir)) {
    throw 'The Windows user profile path could not be resolved.'
}
$root = switch ($App) {
    'LocalTemp' {
        $localAppData = [Environment]::GetFolderPath('LocalApplicationData')
        if (-not [IO.Path]::IsPathFullyQualified($localAppData)) {
            throw 'The Windows LocalAppData path could not be resolved.'
        }
        if ([string]::IsNullOrWhiteSpace($env:LOCALAPPDATA) -or
            -not [IO.Path]::IsPathFullyQualified($env:LOCALAPPDATA) -or
            -not $localAppData.Equals([IO.Path]::GetFullPath($env:LOCALAPPDATA).TrimEnd('\'), [StringComparison]::OrdinalIgnoreCase)) {
            throw 'LOCALAPPDATA differs from the Windows known folder. No LocalTemp targets were touched.'
        }
        Join-Path $localAppData 'Temp'
    }
    'DriveTmp' { 'C:\tmp' }
    'CodexSandboxLogs' {
        $codexHome = Join-Path $profileDir '.codex'
        if (-not [string]::IsNullOrWhiteSpace($env:CODEX_HOME) -and (
            -not [IO.Path]::IsPathFullyQualified($env:CODEX_HOME) -or
            -not $codexHome.Equals([IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath($env:CODEX_HOME)), [StringComparison]::OrdinalIgnoreCase))) {
            throw 'CODEX_HOME differs from the default Codex home. No sandbox logs were touched.'
        }
        Join-Path $codexHome '.sandbox'
    }
    default { Join-Path $profileDir ('.' + $App.ToLowerInvariant() + '\.tmp') }
}
$prefix = $root + '\'
$comparison = [StringComparison]::OrdinalIgnoreCase
$protectedNames = @('.git', '.cargo-lock', '.cargo-build-lock', '.cargo-artifact-lock',
    'package-lock.json', 'npm-shrinkwrap.json', 'pnpm-lock.yaml', 'packages.lock.json')
$runtimeNames = @('plugins', 'marketplaces', 'bundled-marketplaces', 'plugins.sha')
if ($App -eq 'CodexSandboxLogs') {
    $now = [DateTimeOffset]::Now
    $localDate = $now.Date
    $utcDate = $now.UtcDateTime.Date
    $localMidnightUtc = [TimeZoneInfo]::ConvertTimeToUtc($localDate, [TimeZoneInfo]::Local)
    $logCutoffUtc = if ($localMidnightUtc -lt $utcDate) { $localMidnightUtc } else { $utcDate }
}

function Get-CheckedItem([string] $Path) {
    # Inspect each component from the volume root before accessing its children.
    $volume = [IO.Path]::GetPathRoot($Path)
    $current = $volume
    foreach ($part in $Path.Substring($volume.Length).Split('\')) {
        $current = Join-Path $current $part
        $item = Get-Item -LiteralPath $current -Force
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "Link or reparse point: $current"
        }
        if (-not $item.FullName.Equals($current, $comparison)) {
            throw "Path does not use the actual filesystem name: $current"
        }
        if ($item.FullName.StartsWith($prefix, $comparison)) {
            $relative = $item.FullName.Substring($prefix.Length)
            if ($App -eq 'CodexSandboxLogs') {
                if ($item.PSIsContainer -or $item.LastWriteTimeUtc -ge $logCutoffUtc) {
                    throw "Not a closed sandbox log file: $current"
                }
                if ($item.LinkType -eq 'HardLink') {
                    throw "Hard link: $current"
                }
            }
            if (($App -eq 'Codex' -and $runtimeNames -contains $relative) -or
                $protectedNames -contains $item.Name -or
                $item.Name -match '\.lock$|^\.env(?:$|\.)') {
                throw "Protected item: $current"
            }
        }
    }
    return $item
}

function Assert-Unlocked([IO.FileInfo] $File) {
    # This tests exclusive access at this instant. Task activity is checked by the caller.
    $handle = [IO.File]::Open($File.FullName, 'Open', 'Read', 'None')
    $handle.Dispose()
}

function Add-Tree([string] $Path, [System.Collections.Generic.List[object]] $Entries) {
    $item = Get-CheckedItem $Path
    if ($item.PSIsContainer) {
        foreach ($child in (Get-ChildItem -LiteralPath $Path -Force)) {
            Add-Tree $child.FullName $Entries
        }
    } else {
        Assert-Unlocked $item
    }

    # Children precede their parent. The apply pass never removes a directory recursively.
    $Entries.Add($item)
}

function Get-TreeSnapshot([System.Collections.Generic.List[object]] $Entries) {
    $metadata = @(
        $Entries | Sort-Object -Property FullName -CaseSensitive | ForEach-Object {
            [ordered]@{
                path = $_.FullName
                attributes = [int] $_.Attributes
                created = $_.CreationTimeUtc.Ticks
                modified = $_.LastWriteTimeUtc.Ticks
                length = if ($_.PSIsContainer) { $null } else { $_.Length }
            }
        }
    )
    $json = ConvertTo-Json -InputObject $metadata -Compress
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($json)))
}

foreach ($relative in $RelativePath) {
    $result = [ordered]@{
        relative_path = $relative
        path = $relative
        snapshot = ''
        status = 'skipped'
        files = 0
        directories = 0
        bytes = 0L
        message = ''
    }
    $applying = $false
    try {
        $parts = $relative -split '[\\/]'
        if ([string]::IsNullOrWhiteSpace($relative) -or
            @($parts | Where-Object { $_ -match '^\s*$|[. ]$|[:*?"<>|\x00-\x1f]' }).Count) {
            throw 'Use a literal child path without empty, dot, or invalid path components.'
        }
        if ($App -eq 'CodexSandboxLogs') {
            $logName = [regex]::Match($relative, '\Asandbox\.(\d{4}-\d{2}-\d{2})\.log\z', [Text.RegularExpressions.RegexOptions]::IgnoreCase)
            $logDate = [datetime]::MinValue
            if (-not $logName.Success -or
                -not [datetime]::TryParseExact($logName.Groups[1].Value, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::None, [ref] $logDate) -or
                $logDate -ge $localDate -or $logDate -ge $utcDate) {
                throw 'Select a dated sandbox log from before today in both local time and UTC.'
            }
        }
        $path = [IO.Path]::GetFullPath((Join-Path $root ($parts -join '\')))
        if (-not $path.StartsWith($prefix, $comparison)) {
            throw 'Target is outside the task temporary root.'
        }
        $result.path = $path
        $entries = [System.Collections.Generic.List[object]]::new()
        Add-Tree $path $entries
        $result.snapshot = Get-TreeSnapshot $entries
        if ($Apply -and ($ExpectedSnapshots[$relative] -isnot [string] -or
            $ExpectedSnapshots[$relative] -cne $result.snapshot)) {
            throw 'Preview is missing or the tree changed. Inspect again before applying.'
        }
        $applying = $Apply.IsPresent

        foreach ($previous in $entries) {
            if ($Apply) {
                $current = Get-CheckedItem $previous.FullName
                if ($current.Attributes -ne $previous.Attributes -or
                    $current.PSIsContainer -ne $previous.PSIsContainer -or
                    $current.CreationTimeUtc -ne $previous.CreationTimeUtc) {
                    throw "Item changed during cleanup: $($previous.FullName)"
                }
                if ($previous.PSIsContainer) {
                    [IO.Directory]::Delete($current.FullName, $false)
                } else {
                    if ($current.Length -ne $previous.Length -or
                        $current.LastWriteTimeUtc -ne $previous.LastWriteTimeUtc) {
                        throw "File changed during cleanup: $($previous.FullName)"
                    }
                    Assert-Unlocked $current
                    [IO.File]::Delete($current.FullName)
                }
            }
            if ($previous.PSIsContainer) {
                $result.directories++
            } else {
                $result.files++
                $result.bytes += $previous.Length
            }
        }
        $result.status = if ($Apply) { 'deleted' } else { 'preview' }
    } catch {
        if ($applying) { $result.status = 'delete_failed' }
        $result.message = $_.Exception.Message
    }
    [pscustomobject] $result
}
