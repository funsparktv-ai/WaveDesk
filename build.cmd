@echo off
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set GAC=%WINDIR%\Microsoft.NET\assembly\GAC_MSIL
set WMD=%WINDIR%\System32\WinMetadata
"%FW%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /win32manifest:app.manifest /win32icon:icons\wavedesk.ico /out:WaveDesk.exe /r:"%FW%\Accessibility.dll" /r:"%GAC%\System.Runtime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.dll" /r:"%WMD%\Windows.Media.winmd" /r:"%WMD%\Windows.Foundation.winmd" /r:"%WMD%\Windows.Storage.winmd" /r:"%FW%\System.Management.dll" *.cs || exit /b 1
start /wait "" WaveDesk.exe --compile || exit /b 1
echo Built WaveDesk.exe
