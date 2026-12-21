@echo off
setlocal DisableDelayedExpansion
set "compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%compiler%" set "compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%compiler%" (
    echo The .NET Framework C# compiler was not found. 1>&2
    exit /b 1
)
if not exist "%~dp0dist\" mkdir "%~dp0dist"
if not exist "%~dp0dist\" exit /b 1

"%compiler%" /nologo /target:winexe /platform:anycpu /optimize+ /warnaserror+ /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/out:%~dp0dist\FC27-Switcher.exe" "%~dp0FC27-Switcher.cs"
if errorlevel 1 exit /b 1
echo Built "%~dp0dist\FC27-Switcher.exe"
