$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$tests = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$src = Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs' | Where-Object { $_.Name -ne 'Program.cs' } | ForEach-Object { $_.FullName }
$commonRefs = @('/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Web.Extensions.dll')

function Invoke-Compiler {
    param([string[]]$Arguments)
    $old = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    $output = & $csc @Arguments 2>&1
    $code = $LASTEXITCODE
    $ErrorActionPreference = $old
    if ($output) { $output | ForEach-Object { Write-Output $_ } }
    if ($code -ne 0) { throw ("Compiler failed with exit code {0}" -f $code) }
}

Write-Output '-- compiling dummy processes --'
Invoke-Compiler (@('/nologo','/target:winexe','/codepage:65001','/utf8output',('/out:' + (Join-Path $tests 'DummyKeepA.exe'))) + @((Join-Path $tests 'DummyApp.cs')) + $commonRefs)
Invoke-Compiler (@('/nologo','/target:winexe','/codepage:65001','/utf8output',('/out:' + (Join-Path $tests 'DummyKeepB.exe'))) + @((Join-Path $tests 'DummyApp.cs')) + $commonRefs)

Write-Output '-- compiling guard test runner --'
Invoke-Compiler (@('/nologo','/target:exe','/main:GuardTests','/codepage:65001','/utf8output',('/out:' + (Join-Path $tests 'GuardTests.exe'))) + $src + @((Join-Path $tests 'GuardTests.cs')) + $commonRefs)

Write-Output '-- running guard tests --'
Push-Location $tests
try {
    & (Join-Path $tests 'GuardTests.exe') 2>&1 | ForEach-Object { Write-Output $_ }
    $testExit = $LASTEXITCODE
} finally {
    Pop-Location
}
Write-Output ("TEST_EXIT={0}" -f $testExit)
exit $testExit
