@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist bin mkdir bin
set "OPZ=/nologo /codepage:65001 /target:winexe /r:System.Management.dll /win32manifest:src\app.manifest"
rem L'icona e' facoltativa
if exist src\app.ico set "OPZ=%OPZ% /win32icon:src\app.ico"
"%CSC%" %OPZ% /out:"bin\Profili PC.exe" src\Core.cs src\Ui.cs || exit /b 1
"%CSC%" %OPZ% /define:PROVA /out:"bin\Prova Profili PC.exe" src\Core.cs src\Ui.cs || exit /b 1
echo Creati in bin: "Profili PC.exe" e "Prova Profili PC.exe"
