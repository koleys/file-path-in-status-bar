@echo off
REM Build script for File Path in Status Bar
REM Uses MSBuild from Visual Studio 2022 to produce the .vsix

set MSBUILD="C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"

echo.
echo === Restoring packages ===
%MSBUILD% "%~dp0src\FilePathInStatusBar.Vsix\FilePathInStatusBar.Vsix.csproj" /t:Restore /p:Configuration=Debug /v:minimal
if %ERRORLEVEL% neq 0 (
    echo RESTORE FAILED
    exit /b 1
)

echo.
echo === Building VSIX ===
%MSBUILD% "%~dp0src\FilePathInStatusBar.Vsix\FilePathInStatusBar.Vsix.csproj" /t:Build /p:Configuration=Debug /v:minimal
if %ERRORLEVEL% neq 0 (
    echo BUILD FAILED
    exit /b 1
)

echo.
echo === Building Tests ===
dotnet build "%~dp0tests\FilePathInStatusBar.Tests\FilePathInStatusBar.Tests.csproj" -c Debug --no-restore
if %ERRORLEVEL% neq 0 (
    echo TEST BUILD FAILED
    exit /b 1
)

echo.
echo === Running Tests ===
dotnet test "%~dp0tests\FilePathInStatusBar.Tests\FilePathInStatusBar.Tests.csproj" --no-build -v minimal
if %ERRORLEVEL% neq 0 (
    echo TESTS FAILED
    exit /b 1
)

echo.
echo === BUILD SUCCEEDED ===
echo VSIX location: %~dp0src\FilePathInStatusBar.Vsix\bin\Debug\FilePathInStatusBar.Vsix.vsix
echo.
echo To install: double-click the .vsix file above
echo.
