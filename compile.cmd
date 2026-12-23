@echo off
setlocal
cd /d "%~dp0"
set "F=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
set "args=/nologo /optimize+ /platform:x64 /win32icon:lab.ico /r:System.Xaml.dll,System.Web.Extensions.dll,System.Numerics.dll,System.Drawing.dll,System.Windows.Forms.dll /r:%F%\WPF\WindowsBase.dll,%F%\WPF\PresentationFramework.dll,%F%\WPF\PresentationCore.dll"
"%F%\csc.exe" %args% /target:winexe /out:app\CryptoLab.exe Core.cs Engine.cs Assets.cs Research.cs Window.cs Experiment.cs || exit /b 1

