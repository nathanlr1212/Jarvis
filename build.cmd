@echo off
cd /d "%~dp0"
set "fw=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
"%fw%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:Atalhos5.exe /win32icon:Atalhos.ico /r:"%fw%\WPF\WindowsBase.dll" /r:"%fw%\WPF\PresentationCore.dll" /r:"%fw%\WPF\PresentationFramework.dll" /r:"%fw%\WPF\UIAutomationClient.dll" /r:"%fw%\WPF\UIAutomationTypes.dll" /r:System.Xaml.dll /resource:Main.xaml,Main.xaml /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll Desktop.cs App.cs Obs.cs Brave.cs Commands.cs TestControls.cs
exit /b %errorlevel%
