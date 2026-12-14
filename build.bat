@echo off
setlocal
cd /d "%~dp0"
set "fw=%windir%\Microsoft.NET\Framework64\v4.0.30319"
set "args=/nologo /optimize+ /platform:x64 /codepage:65001 /r:%fw%\WPF\PresentationFramework.dll /r:%fw%\WPF\PresentationCore.dll /r:%fw%\WPF\WindowsBase.dll /r:%fw%\System.Xaml.dll /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll"
if /i "%~1"=="check" goto check
"%fw%\csc.exe" %args% /target:winexe /win32icon:game.ico /resource:Shell.xaml,Shell.xaml /resource:game.ico,game.ico /resource:paused.ico,paused.ico /resource:idle.ico,idle.ico /resource:LICENSE,LICENSE /out:GameInputHub.exe *.cs
exit /b %errorlevel%
:check
"%fw%\csc.exe" %args% /target:exe /define:CHECKS /main:Checks /out:Checks.exe *.cs
if errorlevel 1 exit /b 1
Checks.exe
exit /b %errorlevel%
