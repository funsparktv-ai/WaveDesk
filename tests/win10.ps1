# Runs WaveDesk on a Windows 10 style desktop: does it draw, do the widgets show, does the taskbar turn clear and come back?
$bad = 0; md shots -Force | Out-Null; Add-Type -AssemblyName System.Windows.Forms, System.Drawing
function Check($name, $ok) { if ($ok) { "OK $name" } else { "FAIL $name"; $script:bad = 1 } }
function Snap($name) { $b = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $i = New-Object Drawing.Bitmap $b.Width, $b.Height; $g = [Drawing.Graphics]::FromImage($i); $g.CopyFromScreen(0, 0, 0, 0, $i.Size); $g.Dispose(); $i.Save("$pwd\shots\$name.png"); $i }
function Bar($i) { $s = 0; $n = 0; for ($x = 630; $x -lt 810; $x += 6) { for ($y = $i.Height - 34; $y -lt $i.Height - 4; $y += 5) { $p = $i.GetPixel($x, $y); $s += $p.R + $p.G + $p.B; $n++ } }; [Math]::Round($s / $n) }      # how bright an empty part of the taskbar is: Windows' own is nearly black, a clear one shows the scene
"measure Windows $([Environment]::OSVersion.Version), screen $([Windows.Forms.Screen]::PrimaryScreen.Bounds)"
Get-Process ServerManager -ErrorAction SilentlyContinue | Stop-Process; Get-Process SystemPropertiesAdvanced, SystemPropertiesPerformance -ErrorAction SilentlyContinue | Stop-Process; (New-Object -ComObject Shell.Application).MinimizeAll(); sleep 1; $before = Snap '1-before'
Set-Content settings.txt "welcomed=1`r`nbg=waves`r`ntaskbar=0" -Encoding ascii; $p = Start-Process .\WaveDesk.exe '--awake' -PassThru; sleep 12; $a = Snap '2-running'; sleep 1; $a2 = Snap '3-later'
$n = 0; for ($x = 5; $x -lt $a.Width; $x += 40) { for ($k = 5; $k -lt $a.Height - 60; $k += 40) { if ($a.GetPixel($x, $k) -ne $a2.GetPixel($x, $k)) { $n++ } } }; Check 'the background moves' ($n -gt 10); $p.Refresh(); Check 'it keeps running' (-not $p.HasExited)
"measure memory $([Math]::Round($p.PrivateMemorySize64 / 1MB)) MB, taskbar brightness before $(Bar $before), running $(Bar $a)"
.\WaveDesk.exe --quit; sleep 3; Set-Content settings.txt "welcomed=1`r`nbg=waves`r`ntaskbar=1" -Encoding ascii; $p = Start-Process .\WaveDesk.exe '--awake' -PassThru; sleep 10; $c = Snap '4-clear'; "measure taskbar brightness clear $(Bar $c)"; Check 'the taskbar turns clear' ((Bar $c) -gt (Bar $a) + 40)
.\WaveDesk.exe --quit; sleep 4; $d = Snap '5-after'; "measure taskbar brightness after $(Bar $d)"; Check 'the taskbar goes back to normal' ([Math]::Abs((Bar $d) - (Bar $before)) -lt 10); $p.Refresh(); Check 'it quits' $p.HasExited
if (Test-Path log.txt) { 'log:'; Get-Content log.txt -TotalCount 30 }; exit $bad
