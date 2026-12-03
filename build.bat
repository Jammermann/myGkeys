@echo off
setlocal
cd /d "%~dp0"

rem Builds bin\MyGKeys.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
rem No Visual Studio, SDK or NuGet packages needed.
rem
rem   build.bat            build, then start the program
rem   build.bat nostart    build only

rem A running copy locks the exe, so close it first
taskkill /f /im MyGKeys.exe >nul 2>&1

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto nocompiler

if not exist bin mkdir bin

"%CSC%" /nologo /target:winexe /optimize+ /out:bin\MyGKeys.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /recurse:src\*.cs
if errorlevel 1 goto failed

echo.
echo Build OK: bin\MyGKeys.exe
if /i "%~1"=="nostart" goto end
start "" "%~dp0bin\MyGKeys.exe"
timeout /t 3 >nul
goto end

:nocompiler
echo.
echo Could not find csc.exe in the .NET Framework folder:
echo   %WINDIR%\Microsoft.NET\Framework64\v4.0.30319\
echo Install the .NET Framework 4.x (built into Windows 10 and 11) and try again.
pause
exit /b 1

:failed
echo.
echo Build FAILED. See the error messages above.
pause
exit /b 1

:end
endlocal
