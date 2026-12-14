$ErrorActionPreference = "Stop"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path

& $csc /nologo /target:winexe /optimize+ `
    /win32icon:"$dir\ScreenAwake.ico" `
    /out:"$dir\ScreenAwake.exe" `
    /r:"$wpf\PresentationFramework.dll" `
    /r:"$wpf\PresentationCore.dll" `
    /r:"$wpf\WindowsBase.dll" `
    /r:"System.Xaml.dll" `
    /r:"System.Windows.Forms.dll" `
    /r:"System.Drawing.dll" `
    "$dir\NativeMethods.cs" `
    "$dir\SevenSegmentDisplay.cs" `
    "$dir\FrostRenderer.cs" `
    "$dir\MainOverlayWindow.cs" `
    "$dir\Program.cs"

if ($LASTEXITCODE -eq 0) {
    Write-Output "Build succeeded: $dir\ScreenAwake.exe"
} else {
    exit $LASTEXITCODE
}

& $csc /nologo /target:winexe /optimize+ `
    /win32icon:"$dir\ScreenAwake.ico" `
    /win32manifest:"$dir\app.manifest" `
    /out:"$dir\ScreenAwakeSetup.exe" `
    /r:"$wpf\PresentationFramework.dll" `
    /r:"$wpf\PresentationCore.dll" `
    /r:"$wpf\WindowsBase.dll" `
    /r:"System.Xaml.dll" `
    /resource:"$dir\ScreenAwake.exe,ScreenAwake.ScreenAwake.exe" `
    "$dir\Installer.cs"

if ($LASTEXITCODE -eq 0) {
    Write-Output "Installer build succeeded: $dir\ScreenAwakeSetup.exe"
} else {
    exit $LASTEXITCODE
}
