@echo off
rem Adds WaveDesk to the Start menu, starts it with Windows, and checks every 5 minutes that it is still running (not after you quit it).
set "WD=%~dp0WaveDesk.exe"
if not exist "%WD%" ( echo Run build.cmd first. & exit /b 1 )
powershell -NoProfile -Command "$w=$env:WD; $s=(New-Object -ComObject WScript.Shell).CreateShortcut([Environment]::GetFolderPath('Programs')+'\WaveDesk.lnk'); $s.TargetPath=$w; $s.WorkingDirectory=(Split-Path $w); $s.Description='WaveDesk'; $s.Save(); Set-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' WaveDesk $w; $a=New-ScheduledTaskAction -Execute $w -Argument '--ensure' -WorkingDirectory (Split-Path $w); $t=New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(5) -RepetitionInterval (New-TimeSpan -Minutes 5); $o=New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit 0 -Priority 4 -MultipleInstances IgnoreNew; Register-ScheduledTask -TaskName 'WaveDesk keep running' -Action $a -Trigger $t -Settings $o -Force | Out-Null"
if errorlevel 1 exit /b 1
echo WaveDesk is installed.
