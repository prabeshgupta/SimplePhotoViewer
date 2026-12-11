@echo off
rem Builds PhotoViewer.exe from PhotoViewer.cs using the C# compiler that ships with Windows.
cd /d "%~dp0"

set CSC=%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%windir%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
    echo Could not find csc.exe - .NET Framework 4 is required.
    pause
    exit /b 1
)

"%CSC%" /nologo /target:winexe /optimize+ /out:PhotoViewer.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll PhotoViewer.cs
if errorlevel 1 (
    echo.
    echo Build FAILED.
    pause
    exit /b 1
)

echo.
echo Done! PhotoViewer.exe was created in this folder.
pause
