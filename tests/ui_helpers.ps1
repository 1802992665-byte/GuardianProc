$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'UiAutomation.cs') -Raw)
[UiAutomation]::SetProcessDPIAware() | Out-Null
Add-Type -AssemblyName System.Drawing

function Get-AppWindow {
    param([string]$ProcessName = 'GuardianProc')
    $proc = Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $proc) { throw 'APP_NOT_RUNNING' }
    $hwnd = [UiAutomation]::FindMainWindow($proc.Id)
    if ($hwnd -eq [IntPtr]::Zero) { $hwnd = $proc.MainWindowHandle }
    $rect = New-Object UiAutomation+RECT
    [UiAutomation]::GetWindowRect($hwnd, [ref]$rect) | Out-Null
    return [pscustomobject]@{ Process = $proc; Hwnd = $hwnd; X = $rect.L; Y = $rect.T; W = ($rect.R - $rect.L); H = ($rect.B - $rect.T) }
}

function Invoke-AppClick {
    param([int]$LogicalX, [int]$LogicalY, [double]$Scale = 1.5)
    $w = Get-AppWindow
    [UiAutomation]::SetForegroundWindow($w.Hwnd) | Out-Null
    Start-Sleep -Milliseconds 180
    $sx = $w.X + [int][Math]::Round($LogicalX * $Scale)
    $sy = $w.Y + [int][Math]::Round($LogicalY * $Scale)
    [UiAutomation]::Click($sx, $sy)
}

function Save-AppShot {
    param([string]$Name)
    $w = Get-AppWindow
    $full = New-Object System.Drawing.Bitmap(2560, 1600)
    $g = [System.Drawing.Graphics]::FromImage($full)
    $g.CopyFromScreen(0, 0, 0, 0, $full.Size)
    $g.Dispose()
    $crop = $full.Clone((New-Object System.Drawing.Rectangle($w.X, $w.Y, $w.W, $w.H)), [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $out = Join-Path $PSScriptRoot $Name
    $crop.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
    $crop.Dispose()
    $full.Dispose()
    return $out
}
