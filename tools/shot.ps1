param(
    [string]$Out = "shots\ui.png",
    [string]$ProcessName = "ShutdownSentry-Setup",
    [int]$WaitSeconds = 3,
    [int]$Pad = 0,
    [int]$FocusDelayMs = 400
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class Win32Shot {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
}
"@

[Win32Shot]::SetProcessDPIAware() | Out-Null
Start-Sleep -Seconds $WaitSeconds
$p = Get-Process -Name $ProcessName -ErrorAction Stop | Where-Object { $_.MainWindowHandle -ne 0 } | Select-Object -First 1
if (-not $p) { throw "未找到窗口进程" }
[Win32Shot]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Milliseconds $FocusDelayMs

$r = New-Object Win32Shot+RECT
[Win32Shot]::GetWindowRect($p.MainWindowHandle, [ref]$r) | Out-Null
$x = [Math]::Max(0, $r.Left - $Pad)
$y = [Math]::Max(0, $r.Top - $Pad)
$w = ($r.Right - $r.Left) + ($Pad * 2)
$h = ($r.Bottom - $r.Top) + ($Pad * 2)
$bmp = New-Object System.Drawing.Bitmap($w, $h)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($x, $y, 0, 0, (New-Object System.Drawing.Size($w, $h)))
$full = Join-Path (Get-Location) $Out
$bmp.Save($full, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()
"captured $full ($w x $h)"
