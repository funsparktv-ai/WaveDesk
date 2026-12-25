# A person with a mouse: the two new switches, the tour, and what someone sees after an update.
$bad = 0; md shots -Force | Out-Null; Add-Type -AssemblyName System.Windows.Forms, System.Drawing; $here = "$pwd"
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class W {
    [StructLayout(LayoutKind.Sequential)] public struct RC { public int L, T, R, B; } [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t); [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l); [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y); [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint x, uint y, uint d, IntPtr e); [DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, IntPtr e); [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h); [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RC r); [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
}
'@
function Check($n, $ok) { if ($ok) { "OK $n" } else { "FAIL $n"; $script:bad = 1 } }
function Snap($n) { $i = New-Object Drawing.Bitmap $w, $h; $g = [Drawing.Graphics]::FromImage($i); $g.CopyFromScreen(0, 0, 0, 0, $i.Size); $g.Dispose(); $i.Save("$here\shots\$n.png"); $i.Dispose() }
function Win($t) { [W]::FindWindow([NullString]::Value, $t) } function Seen($t) { $z = Win $t; $z -ne [IntPtr]::Zero -and [W]::IsWindowVisible($z) }
function State { Remove-Item test-state.txt -ErrorAction SilentlyContinue; [void][W]::PostMessage((Win 'WaveDesk hotkey'), 0x8007, 0, 0); for ($i = 0; $i -lt 40 -and -not (Test-Path test-state.txt); $i++) { sleep -Milliseconds 50 }; sleep -Milliseconds 60; @(Get-Content test-state.txt) } function Tour { @(State | Where-Object { $_ -like 'tour *' })[0] }
function Press($x, $y) { [void][W]::SetCursorPos($x, $y); sleep -Milliseconds 350; [W]::mouse_event(2, 0, 0, 0, 0); sleep -Milliseconds 100 } function Let { [W]::mouse_event(4, 0, 0, 0, 0) } function Click($x, $y) { Press $x $y; Let; sleep -Milliseconds 700 }
function Drag($x, $y, $x2, $y2) { Press $x $y; for ($k = 1; $k -le 24; $k++) { [void][W]::SetCursorPos([int]($x + ($x2 - $x) * $k / 24), [int]($y + ($y2 - $y) * $k / 24)); sleep -Milliseconds 20 }; Let; sleep 1 }
function In($t, $x, $y) { $r = New-Object W+RC; [void][W]::GetWindowRect((Win $t), [ref]$r); Click ($r.L + 58 + $x) ($r.T + 58 + $y) }
function Key([byte[]]$k) { foreach ($q in $k) { [W]::keybd_event($q, 0, 0, 0) }; sleep -Milliseconds 60; [array]::Reverse($k); foreach ($q in $k) { [W]::keybd_event($q, 0, 2, 0) }; sleep -Milliseconds 900 }
$w = [W]::GetSystemMetrics(0); $h = [W]::GetSystemMetrics(1); "measure screen ${w}x$h"; $cols = [int][Math]::Floor(($w - 26) / 174); $ox = [int][Math]::Floor(($w - ($cols * 174 - 14)) / 2)
Get-Process SystemPropertiesAdvanced, SystemPropertiesPerformance, WaveDesk -ErrorAction SilentlyContinue | Stop-Process; (New-Object -ComObject Shell.Application).MinimizeAll(); Remove-Item log.txt -ErrorAction SilentlyContinue
# ---- after an update from 1.1.1
Set-Content settings.txt "welcomed=1`r`nbg=waves`r`ntheme=night`r`nversion=1.1.1`r`nsort.auto=0" -Encoding ascii; Set-Content widgets.txt "clock|S|0|0|glass|white|`r`nsystem|M|0|1|dark|white|" -Encoding ascii
$p = Start-Process .\WaveDesk.exe '--awake' -PassThru; for ($i = 0; $i -lt 40 -and -not (Seen 'WaveDesk news'); $i++) { sleep -Milliseconds 500 }; sleep 1; Snap '1-news'; Check 'the list of changes shows after an update' (Seen 'WaveDesk news'); Key 13; sleep 1; Check 'it closes with Enter' (-not (Seen 'WaveDesk news'))
# ---- widgets: locked first, then free
Drag ($ox + 80) 116 ($ox + 470) 290; $a = Get-Content widgets.txt; Check 'locked: a widget snaps to the grid' ($a -match '^clock\|S\|[1-9]' -and $a -notmatch 'at='); [void][W]::PostMessage((Win 'WaveDesk hotkey'), 0x8003, 0, 0); sleep 2; $room = $h -ge 760
In 'WaveDesk settings' 604 404; Snap '2-settings'; Check 'the search bar can be switched on' ((Get-Content settings.txt) -contains 'search.bar=1'); In 'WaveDesk settings' 604 440; Check 'widgets can be unlocked' ((Get-Content settings.txt) -contains 'widgets.free=1'); Key 27; sleep 1; Snap '3-bar'
$l = (Get-Content widgets.txt | Where-Object { $_ -like 'clock*' }) -split '\|'; $cx = $ox + [int]$l[2] * 174 + 80; $cy = 36 + [int]$l[3] * 174 + 80; Drag $cx $cy 603 ($h - 293); $a = (Get-Content widgets.txt | Where-Object { $_ -like 'clock*' }); "measure clock line $a"; Check 'unlocked: a widget stays exactly where it is dropped' ($a -match "at=523%2C$($h - 373)")
Drag 523 ($h - 293) 700 ($h - 293); $a = (Get-Content widgets.txt | Where-Object { $_ -like 'clock*' }); Check 'it can be nudged again' ($a -match "at=700%2C"); $spot = $a
Click ([int]($w / 2)) 59; Check 'the search bar opens search' (Seen 'WaveDesk search'); Key 27; sleep 1; Drag ([int]($w / 2) - 150) 59 ([int]($w / 2) - 100) 200; Check 'the search bar can be moved too' ([bool]((Get-Content settings.txt) -match '^search\.at=')); Snap '4-free'
.\WaveDesk.exe --quit; sleep 3; $p = Start-Process .\WaveDesk.exe '--awake' -PassThru; sleep 9; Check 'everything is in the same place after a restart' ((Get-Content widgets.txt) -contains $spot); Check 'the list of changes does not come back' (-not (Seen 'WaveDesk news')); Snap '5-restart'
[void][W]::PostMessage((Win 'WaveDesk hotkey'), 0x8003, 0, 0); sleep 2; In 'WaveDesk settings' 604 440; Key 27; sleep 1; $a = Get-Content widgets.txt; Snap '6-locked-again'; Check 'locking lines them up again and loses none' (-not ($a -match 'at=') -and $a.Count -eq 2); .\WaveDesk.exe --quit; sleep 3
# ---- a new person: the first start, then the tour by really doing it
Remove-Item settings.txt, widgets.txt -ErrorAction SilentlyContinue; $p = Start-Process .\WaveDesk.exe '--awake' -PassThru; sleep 13; In 'WaveDesk background' 548 599; sleep 1; In 'WaveDesk background' 548 359; sleep 1; In 'WaveDesk background' 200 145; In 'WaveDesk background' 368 263; sleep 4; Snap '7-tour'; "measure $(Tour)"; Check 'the tour starts after the first start' (Seen 'WaveDesk tour')
Drag ($ox + 254) 116 ($ox + 254) 640; Snap '8-tour-done'; sleep 2; $t = Tour; "measure $t"; Check 'moving a widget moves the tour on' ($t -eq 'tour dock')
$o = (State)[-1] -split '\|'; $dy = $h - 40 - 46; $s0 = [int]($w / 2 - ($o.Count * 66 - 14) / 2 + 26); Drag $s0 $dy ($s0 + 140) $dy; sleep 2; $t = Tour; "measure $t"; Check 'moving a dock icon moves it on' ($t -eq 'tour menu')
[void][W]::PostMessage((Win 'WaveDesk hotkey'), 0x8009, 0, [IntPtr](($h - 170) * 65536 + [int]($w / 2) + 200)); sleep 1; Snap '9-tour-menu'; Key 27; sleep 2; $t = Tour; "measure $t"; Check 'the menu moves it on' ($t -eq 'tour search')
Key 18, 32; Snap '10-tour-search'; sleep 1; Key 27; sleep 2; $t = Tour; "measure $t"; Check 'searching finishes it' ($t -eq 'tour end'); Snap '11-tour-end'; In 'WaveDesk tour' 406 195; sleep 1; Check 'Done closes it' (-not (Seen 'WaveDesk tour')); .\WaveDesk.exe --quit; sleep 2
if (Test-Path log.txt) { 'log:'; Get-Content log.txt -TotalCount 20; $bad = 1 }; exit $bad
