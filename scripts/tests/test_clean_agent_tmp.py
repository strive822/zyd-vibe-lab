"""Run with PowerShell 7 on Windows; all fixtures live under a unique Pi temp root."""
import os
import shutil
import subprocess
import sys
import unittest
from pathlib import Path


@unittest.skipUnless(sys.platform == 'win32' and shutil.which('pwsh'), 'requires Windows and pwsh')
class CleanAgentTmp(unittest.TestCase):
    def test_fixed_root_guards(self):
        helper = Path(__file__).resolve().parents[2] / 'skills/clean-agent-tmp/scripts/Remove-AgentTmpItems.ps1'
        result = subprocess.run(['pwsh', '-NoProfile', '-NonInteractive', '-Command', r'''
$ErrorActionPreference = 'Stop'
$helper = $env:TEST_CLEAN_HELPER
$base = Join-Path ([Environment]::GetFolderPath('UserProfile')) '.pi\.tmp'
function Assert-Directory($path) {
    $current = [IO.Path]::GetPathRoot($path)
    foreach ($part in $path.Substring($current.Length).Split('\')) {
        $current = Join-Path $current $part
        $item = Get-Item -LiteralPath $current -Force
        if (!$item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw 'Unsafe test ancestor'
        }
    }
    return $item.CreationTimeUtc.Ticks
}
function Assert-Fixture {
    if ((Assert-Directory $root) -ne $created) { throw 'Fixture replaced' }
    if ($file -and (Test-Path -LiteralPath $file)) {
        $item = Get-Item -LiteralPath $file -Force
        if ($item.PSIsContainer -or $item.LinkType -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
            $item.CreationTimeUtc.Ticks -ne $stamp) { throw 'Fixture file replaced' }
    }
}
function New-FixtureFile($path) {
    Assert-Fixture
    $stream = [IO.File]::Open($path, 'CreateNew', 'Write', 'None')
    try { $stream.WriteByte(1) } finally { $stream.Dispose() }
    return [IO.File]::GetCreationTimeUtc($path).Ticks
}
try { $null = Assert-Directory $base } catch [System.Management.Automation.ItemNotFoundException] { exit 77 }
$id = 'clean-test-' + [guid]::NewGuid().ToString('N')
$root = Join-Path $base $id
$created = (New-Item -Type Directory -Path $root).CreationTimeUtc.Ticks
$file = $null
try {
    foreach ($name in '.cargo-lock','.cargo-build-lock','.cargo-artifact-lock','Cargo.lock','.env.local','.git','package-lock.json','yarn.lock','pnpm-lock.yaml') {
        $file = Join-Path $root $name
        $stamp = New-FixtureFile $file
        $result = & $helper -App Pi -RelativePath $id
        if ($result.status -ne 'skipped' -or $result.message -notlike 'Protected item:*') { throw "Unprotected: $name" }
        Assert-Fixture
        [IO.File]::Delete($file)
    }
    $path = "$id\sample.log"
    $file = Join-Path $base $path
    $stamp = New-FixtureFile $file
    $plan = & $helper -App Pi -RelativePath $path
    if ($plan.status -ne 'preview' -or !(Test-Path -LiteralPath $file)) { throw 'Bad preview' }
    $bad = & $helper -App Pi -RelativePath $path -Apply -ExpectedSnapshots @{$path = @()}
    if ($bad.status -ne 'skipped' -or !(Test-Path -LiteralPath $file)) { throw 'Accepted invalid snapshot' }
    foreach ($invalid in "$id\..\$path", "$id\*", $file) {
        if ((& $helper -App Pi -RelativePath $invalid).status -ne 'skipped') { throw 'Accepted invalid path' }
    }
    $snap = @{$path = $plan.snapshot}
    Assert-Fixture
    [IO.File]::AppendAllText($file, 'changed')
    $stale = & $helper -App Pi -RelativePath $path -Apply -ExpectedSnapshots $snap
    if ($stale.status -ne 'skipped' -or !(Test-Path -LiteralPath $file)) { throw 'Accepted stale snapshot' }
    $handle = [IO.File]::Open($file, 'Open', 'Read', 'None')
    try {
        if ((& $helper -App Pi -RelativePath $path).status -ne 'skipped') { throw 'Accepted open file' }
    } finally { $handle.Dispose() }
    $plan = & $helper -App Pi -RelativePath $path
    $done = & $helper -App Pi -RelativePath $path -Apply -ExpectedSnapshots @{$path = $plan.snapshot}
    if ($done.status -ne 'deleted' -or (Test-Path -LiteralPath $file)) { throw 'Apply failed' }
} finally {
    # Never delete a leftover file on failure. Preserve unexpected contents for inspection.
    Assert-Fixture
    if (!(Get-ChildItem -LiteralPath $root -Force)) {
        Assert-Fixture
        [IO.Directory]::Delete($root, $false)
    }
}
'''], env={**os.environ, 'TEST_CLEAN_HELPER': str(helper)})
        if result.returncode == 77:
            self.skipTest('Pi temp root is not installed')
        result.check_returncode()
