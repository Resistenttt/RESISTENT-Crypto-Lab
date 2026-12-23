@echo off
setlocal
cd /d "%~dp0"
if not exist dist mkdir dist
copy /y README.md app\README.md >nul
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; Compress-Archive -Path app\CryptoLab.exe,app\node.exe,app\NOTICE.txt,app\studio.mjs,app\bridge.mjs,app\README.md -DestinationPath payload.zip -Force" || exit /b 1
set "CC=%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "flags=/nologo /target:winexe /platform:x64 /optimize+ /win32icon:lab.ico /resource:payload.zip /r:System.Windows.Forms.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,Microsoft.CSharp.dll"
"%CC%" %flags% /out:dist\RESISTENT-CRYPTO-LAB-1.1-Portable.exe Launcher.cs || exit /b 1
"%CC%" %flags% /define:SETUP /out:dist\RESISTENT-CRYPTO-LAB-1.1-Setup.exe Launcher.cs || exit /b 1

