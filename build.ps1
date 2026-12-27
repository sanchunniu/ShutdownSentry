# 编译「关机守夜人」：提醒程序、设置程序、独立卸载程序、安装程序
# 使用系统自带 .NET Framework 4.x 的 csc，无需安装 .NET SDK / Visual Studio

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$src = Join-Path $root "src"
$app = Join-Path $root "app"
$common = Join-Path $app "src\Common"
$checker = Join-Path $app "src\Checker"
$settings = Join-Path $app "src\Settings"
$ui = Join-Path $app "ui"
$tools = Join-Path $root "tools"
$build = Join-Path $root "build"
$dist = Join-Path $root "dist"

$fw = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $fw "csc.exe"
if (-not (Test-Path $csc)) { throw "找不到 csc.exe: $csc" }

$required = @(
    "$src\Installer.cs", "$src\SetupUI.xaml",
    "$app\app.manifest", "$root\app.manifest",
    "$checker\Program.cs", "$checker\ReminderWindow.cs", "$checker\ToastWindow.cs",
    "$settings\Program.cs", "$settings\SettingsWindow.cs",
    "$ui\ReminderView.xaml", "$ui\ToastView.xaml", "$ui\SettingsUI.xaml",
    "$tools\app.ico", "$tools\app-preview.png", "$tools\SetupBanner.png"
)
foreach ($f in $required) {
    if (-not (Test-Path $f)) { throw "缺少文件: $f" }
}

New-Item -ItemType Directory -Force -Path $build | Out-Null
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$references = @(
    "System.dll",
    "System.Core.dll",
    "System.Xml.dll",
    "System.Drawing.dll",
    "System.Windows.Forms.dll",
    "Microsoft.CSharp.dll",
    "System.Xaml.dll",
    "$fw\WPF\PresentationFramework.dll",
    "$fw\WPF\PresentationCore.dll",
    "$fw\WPF\WindowsBase.dll"
)

function Compile-App {
    param(
        [string]$Output,
        [string]$Manifest,
        [string[]]$Sources,
        [string[]]$Resources,
        [string]$Define = ""
    )
    $args = New-Object System.Collections.Generic.List[string]
    $args.Add("/nologo")
    $args.Add("/target:winexe")
    $args.Add("/platform:anycpu")
    $args.Add("/optimize+")
    $args.Add("/langversion:5")
    $args.Add("/codepage:65001")
    $args.Add("/out:$Output")
    $args.Add("/win32icon:$tools\app.ico")
    $args.Add("/win32manifest:$Manifest")
    if ($Define) { $args.Add("/define:$Define") }
    foreach ($r in $Resources) { $args.Add("/resource:$r") }
    foreach ($r in $references) { $args.Add("/reference:$r") }
    foreach ($s in $Sources) { $args.Add($s) }
    & $csc $args.ToArray()
    if ($LASTEXITCODE -ne 0) { throw "编译失败: $Output (退出码 $LASTEXITCODE)" }
}

Write-Host "正在编译提醒程序..." -ForegroundColor Cyan
$appSources = @(Get-ChildItem $common -Filter *.cs | ForEach-Object { $_.FullName }) +
              @(Get-ChildItem $checker -Filter *.cs | ForEach-Object { $_.FullName })
Compile-App -Output (Join-Path $build "ShutdownSentry.exe") -Manifest (Join-Path $app "app.manifest") `
    -Sources $appSources `
    -Resources @("$ui\ReminderView.xaml,ReminderView.xaml", "$ui\ToastView.xaml,ToastView.xaml")

Write-Host "正在编译设置程序..." -ForegroundColor Cyan
$settingsSources = @(Get-ChildItem $common -Filter *.cs | ForEach-Object { $_.FullName }) +
                   @(Get-ChildItem $settings -Filter *.cs | ForEach-Object { $_.FullName })
Compile-App -Output (Join-Path $build "ShutdownSentrySettings.exe") -Manifest (Join-Path $app "app.manifest") `
    -Sources $settingsSources `
    -Resources @("$ui\SettingsUI.xaml,SettingsUI.xaml")

Write-Host "正在编译独立卸载程序..." -ForegroundColor Cyan
$setupSources = @("$src\Installer.cs", "$common\Icon.cs", "$common\SingleInstanceGuard.cs")
$uninstallerOut = Join-Path $build "ShutdownSentryUninstaller.exe"
$uninstallerResources = @(
    "$src\SetupUI.xaml,SetupUI.xaml",
    "$tools\app-preview.png,SetupLogo.png"
)
# Use the same assembly identity as setup so SetupUI.xaml vector icons resolve in both.
$uninstallerAssemblyDir = Join-Path $build "_uninstaller"
New-Item -ItemType Directory -Force $uninstallerAssemblyDir | Out-Null
$uninstallerAssembly = Join-Path $uninstallerAssemblyDir "ShutdownSentry-Setup.exe"
Compile-App -Output $uninstallerAssembly -Manifest (Join-Path $root "app.manifest") `
    -Sources $setupSources -Resources $uninstallerResources -Define "UNINSTALLER_ONLY"
Copy-Item $uninstallerAssembly $uninstallerOut -Force
Copy-Item $uninstallerOut (Join-Path $dist "ShutdownSentry-Uninstaller.exe") -Force

Write-Host "正在编译安装程序..." -ForegroundColor Cyan
$setupResources = @(
    "$src\SetupUI.xaml,SetupUI.xaml",
    "$tools\app-preview.png,SetupLogo.png",
    "$build\ShutdownSentry.exe,ShutdownSentry.exe",
    "$build\ShutdownSentrySettings.exe,ShutdownSentrySettings.exe",
    "$build\ShutdownSentryUninstaller.exe,Uninstaller.exe",
    "$tools\SetupBanner.png,SetupBanner.png"
)
Compile-App -Output (Join-Path $dist "ShutdownSentry-Setup.exe") -Manifest (Join-Path $root "app.manifest") `
    -Sources $setupSources -Resources $setupResources

$out = Get-Item (Join-Path $dist "ShutdownSentry-Setup.exe")
Write-Host ("编译成功: {0}  ({1:N0} KB)" -f $out.FullName, ($out.Length / 1KB)) -ForegroundColor Green
