@echo off
rem Builds WaveDesk and packs it into dist\WaveDesk-Setup.exe and dist\WaveDesk-Standalone.zip
rem setup\make.cmd test also saves the desktop first and adds "Put my desktop back"
cd /d "%~dp0.."
set EXTRA=
if /i "%~1"=="test" set EXTRA=/define:TEST
call "%~dp0..\build.cmd" || exit /b 1
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
if exist dist rd /s /q dist
md dist\app || exit /b 1
for %%D in (shaders backs music icons\dock native) do md dist\app\%%D
copy /y WaveDesk.exe dist\app >nul & copy /y WaveDesk.exe.config dist\app >nul & copy /y README.md dist\app >nul & copy /y CHANGES.md dist\app >nul & copy /y dock.example.txt dist\app >nul & copy /y PRIVACY.md dist\app >nul & copy /y TERMS.md dist\app >nul & copy /y SETUP.md dist\app >nul & copy /y LICENSE dist\app >nul || exit /b 1
copy /y shaders\*.cso dist\app\shaders >nul & copy /y backs\*.jpg dist\app\backs >nul & copy /y music\*.m4a dist\app\music >nul & copy /y native\taskbar.dll dist\app\native >nul & copy /y native\mingw-w64-COPYING.txt dist\app\native >nul || exit /b 1
rem only the icons that belong to WaveDesk, never your own
setlocal enabledelayedexpansion
for /f "delims=" %%F in ('git ls-files icons') do ( set "F=%%F" & set "F=!F:/=\!" & copy /y "!F!" "dist\app\!F!" >nul || exit /b 1 )
endlocal
if not exist "dist\app\icons\dock\Settings and widgets.png" ( echo Icons are missing. & exit /b 1 )
rem the standalone zip: the same program in one folder, with the guide as plain text on top
md dist\zip & xcopy /e /i /q /y dist\app dist\zip\WaveDesk >nul || exit /b 1
powershell -NoProfile -Command "$t=[IO.File]::ReadAllText('SETUP.md') -replace '\[(.+?)\]\((.+?)\)','$1 ($2)' -replace '\*\*','' -replace '`','' -replace '(?m)^#+ ','' -replace '\r?\n',[Environment]::NewLine; [IO.File]::WriteAllText((Join-Path $pwd 'dist\zip\WaveDesk\Read me first.txt'),$t); Add-Type -AssemblyName System.IO.Compression.FileSystem; [IO.Compression.ZipFile]::CreateFromDirectory((Join-Path $pwd 'dist\zip'),(Join-Path $pwd 'dist\WaveDesk-Standalone.zip'),'Optimal',$false)" || exit /b 1
rd /s /q dist\zip
set REF=/r:"%FW%\System.IO.Compression.dll" /win32icon:icons\wavedesk.ico /win32manifest:setup\setup.manifest
"%FW%\csc.exe" /nologo /target:winexe /optimize+ %EXTRA% %REF% /out:dist\app\uninstall.exe setup\Setup.cs Look.cs || exit /b 1
powershell -NoProfile -Command "Add-Type -AssemblyName System.IO.Compression.FileSystem; [IO.Compression.ZipFile]::CreateFromDirectory('dist\app','dist\pack.zip','Optimal',$false)" || exit /b 1
"%FW%\csc.exe" /nologo /target:winexe /optimize+ %EXTRA% %REF% /resource:dist\pack.zip,pack.zip /out:dist\WaveDesk-Setup.exe setup\Setup.cs Look.cs || exit /b 1
del dist\pack.zip
echo Made dist\WaveDesk-Setup.exe and dist\WaveDesk-Standalone.zip
