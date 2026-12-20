@echo off
setlocal
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo csc.exe not found. Please install .NET Framework 4.x.
  exit /b 1
)
set ICON=
if exist "PowerPilot.ico" set ICON=/win32icon:PowerPilot.ico
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu %ICON% /out:PowerPilot.exe ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll PowerPilot.cs
if errorlevel 1 (
  echo Build failed.
  exit /b 1
)
echo Build OK: PowerPilot.exe
