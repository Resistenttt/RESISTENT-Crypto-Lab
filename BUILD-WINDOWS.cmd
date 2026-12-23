@echo off
setlocal
cd /d "%~dp0"
where npm.cmd >nul || exit /b 1
call npm.cmd ci --ignore-scripts --cache .cache --no-audit || exit /b 1
node deps.cjs || exit /b 1
.\node.exe bundle.cjs || exit /b 1
.\node.exe verify.mjs || exit /b 1
call compile.cmd || exit /b 1
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /r:System.Numerics.dll,System.Web.Extensions.dll /out:app\Checks.exe Engine.cs Core.cs Checks.cs || exit /b 1
app\Checks.exe || exit /b 1
call pack.cmd || exit /b 1
echo BUILD OK
