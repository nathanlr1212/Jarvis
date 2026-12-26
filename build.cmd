@echo off
cd /d "%~dp0"
python pack.py || exit /b 1
set "fw=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
"%fw%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:Jarvis.exe /win32icon:Jarvis.ico /r:"%fw%\WPF\WindowsBase.dll" /r:"%fw%\WPF\PresentationCore.dll" /r:"%fw%\WPF\PresentationFramework.dll" /r:System.Xaml.dll /resource:Main.xaml,Main.xaml /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /resource:voice.zip,voice.zip /r:System.Drawing.dll /r:System.Windows.Forms.dll Jarvis.cs Audio.cs Desktop.cs
exit /b %errorlevel%

