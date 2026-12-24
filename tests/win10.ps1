# Runs WaveDesk on a Windows 10 style desktop: does it draw, do the widgets show, does the taskbar turn clear and come back?
$bad = 0; md shots -Force | Out-Null; Add-Type -AssemblyName System.Windows.Forms, System.Drawing
function Check($name, $ok) { if ($ok) { "OK $name" } else { "FAIL $name"; $script:bad = 1 } }
function Snap($name) { $b = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $i = New-Object Drawing.Bitmap $b.Width, $b.Height; $g = [Drawing.Graphics]::FromImage($i); $g.CopyFromScreen(0, 0, 0, 0, $i.Size); $g.Dispose(); $i.Save("$pwd\shots\$name.png"); $i }
function Spread($i, $y) { $s = 0; for ($x = 300; $x -lt $i.Width - 400; $x += 7) { $p = $i.GetPixel($x, $y); $q = $i.GetPixel($x + 7, $y); $s += [Math]::Abs($p.R - $q.R) + [Math]::Abs($p.G - $q.G) + [Math]::Abs($p.B - $q.B) }; $s }      # a clear taskbar shows the scene, a normal one is flat
"measure Windows $([Environment]::OSVersion.Version), screen $([Windows.Forms.Screen]::PrimaryScreen.Bounds)"
Get-Process ServerManager -ErrorAction SilentlyContinue | Stop-Process; (New-Object -ComObject Shell.Application).MinimizeAll(); sleep 1; $before = Snap '1-before'; $y = $before.Height - 3
Set-Content settings.txt "welcomed=1`r`nbg=anime`r`ntaskbar=0" -Encoding ascii; $p = Start-Process .\WaveDesk.exe '--awake' -PassThru; sleep 12; $a = Snap '2-running'; sleep 1; $a2 = Snap '3-later'
$n = 0; for ($x = 5; $x -lt $a.Width; $x += 40) { for ($k = 5; $k -lt $a.Height - 60; $k += 40) { if ($a.GetPixel($x, $k) -ne $a2.GetPixel($x, $k)) { $n++ } } }; Check 'the background moves' ($n -gt 10); $p.Refresh(); Check 'it keeps running' (-not $p.HasExited)
"measure memory $([Math]::Round($p.PrivateMemorySize64 / 1MB)) MB, taskbar spread before $(Spread $before $y), running $(Spread $a $y)"
.\WaveDesk.exe --quit; sleep 3; Set-Content settings.txt "welcomed=1`r`nbg=anime`r`ntaskbar=1" -Encoding ascii; $p = Start-Process .\WaveDesk.exe '--awake' -PassThru; sleep 10; $c = Snap '4-clear'; "measure taskbar spread clear $(Spread $c $y)"; Check 'the taskbar turns clear' ((Spread $c $y) -gt 3 * (Spread $a $y) + 50)
.\WaveDesk.exe --quit; sleep 4; $d = Snap '5-after'; "measure taskbar spread after $(Spread $d $y)"; Check 'the taskbar goes back to normal' ((Spread $d $y) -le (Spread $before $y) + 50); $p.Refresh(); Check 'it quits' $p.HasExited
if (Test-Path log.txt) { 'log:'; Get-Content log.txt -TotalCount 30 }; exit $bad
