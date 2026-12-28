$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $csc)) {
    throw '找不到 .NET Framework 4.x 的 csc.exe。'
}

$sources = Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName }
$icon = Join-Path $root 'assets\app.ico'
$manifest = Join-Path $root 'src\app.manifest'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null

function Build-Variant {
    param([string]$Platform, [string]$OutputPath)
    $compilerArgs = @(
        '/nologo',
        '/target:winexe',
        ('/platform:' + $Platform),
        '/optimize+',
        '/codepage:65001',
        '/utf8output',
        '/warn:4',
        ('/out:' + $OutputPath),
        ('/win32icon:' + $icon),
        ('/win32manifest:' + $manifest),
        ('/resource:' + $icon + ',GuardianProc.app.ico'),
        '/reference:System.dll',
        '/reference:System.Core.dll',
        '/reference:System.Drawing.dll',
        '/reference:System.Windows.Forms.dll',
        '/reference:System.Web.Extensions.dll'
    ) + $sources

    $stdoutFile = [System.IO.Path]::GetTempFileName()
    $stderrFile = [System.IO.Path]::GetTempFileName()
    try {
        $compileProcess = Start-Process -FilePath $csc -ArgumentList $compilerArgs -Wait -PassThru -NoNewWindow -RedirectStandardOutput $stdoutFile -RedirectStandardError $stderrFile
        $exitCode = $compileProcess.ExitCode
        $stdoutText = if (Test-Path -LiteralPath $stdoutFile) { [System.IO.File]::ReadAllText($stdoutFile) } else { '' }
        $stderrText = if (Test-Path -LiteralPath $stderrFile) { [System.IO.File]::ReadAllText($stderrFile) } else { '' }
        if ($stdoutText.Trim()) { Write-Output $stdoutText.TrimEnd() }
        if ($stderrText.Trim()) { Write-Output $stderrText.TrimEnd() }
    }
    finally {
        Remove-Item -LiteralPath $stdoutFile, $stderrFile -Force -ErrorAction SilentlyContinue
    }
    if ($exitCode -ne 0) {
        throw ("编译失败（{0}），csc 退出码：{1}" -f $Platform, $exitCode)
    }
    $file = Get-Item -LiteralPath $OutputPath
    Write-Output ("BUILT: {0} ({1:N0} bytes)" -f $file.FullName, $file.Length)
}

Build-Variant 'anycpu' (Join-Path $root 'GuardianProc.exe')
Build-Variant 'x86' (Join-Path $dist 'GuardianProc-x86.exe')
Build-Variant 'x64' (Join-Path $dist 'GuardianProc-x64.exe')
