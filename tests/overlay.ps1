# A PC with an invisible full-screen window on top (graphics, recording and chat overlays do this). First start, then a real mouse.
param([string]$Kind = 'none'); $bad = 0; md shots -Force | Out-Null; Add-Type -AssemblyName System.Windows.Forms, System.Drawing; $here = "$pwd"
Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing @'
using System; using System.Drawing; using System.Runtime.InteropServices; using System.Windows.Forms;
public static class W {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t); [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h); [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y); [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint x, uint y, uint d, IntPtr e); [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int s);
    public static int State() { int s; SHQueryUserNotificationState(out s); return s; }
}
public class Over : Form {      // see-through, on top of everything, not in the taskbar, lets clicks through or not
    int ex; public Over(int e) { ex = e; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Bounds = Screen.PrimaryScreen.Bounds; Text = "Some overlay"; if ((e & 0x100000) != 0) { BackColor = Color.Magenta; TransparencyKey = Color.Magenta; } else Opacity = 0.01; }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= ex & ~0x100000; return c; } } protected override bool ShowWithoutActivation { get { return true; } }
}
'@
function Check($n, $ok) { if ($ok) { "OK $Kind`: $n" } else { "FAIL $Kind`: $n"; $script:bad = 1 } }
function Snap($n) { $b = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $i = New-Object Drawing.Bitmap $b.Width, $b.Height; $g = [Drawing.Graphics]::FromImage($i); $g.CopyFromScreen(0, 0, 0, 0, $i.Size); $g.Dispose(); $i.Save("$here\shots\$Kind-$n.png"); $i }
function Wait($s) { $t = (Get-Date).AddSeconds($s); while ((Get-Date) -lt $t) { [Windows.Forms.Application]::DoEvents(); sleep -Milliseconds 20 } }
function Park { [void][W]::SetCursorPos(900, 764); Wait 2.5 }      # on the taskbar, away from the desktop
function Drag($x, $y, $x2, $y2) { [void][W]::SetCursorPos($x, $y); Wait 0.4; [W]::mouse_event(2, 0, 0, 0, 0); Wait 0.2; for ($k = 1; $k -le 20; $k++) { [void][W]::SetCursorPos($x + ($x2 - $x) * $k / 20, $y + ($y2 - $y) * $k / 20); Wait 0.04 }; [W]::mouse_event(4, 0, 0, 0, 0); Wait 2 }
Get-Process WaveDesk -ErrorAction SilentlyContinue | Stop-Process; Get-Process SystemPropertiesAdvanced, SystemPropertiesPerformance -ErrorAction SilentlyContinue | Stop-Process; Remove-Item settings.txt, widgets.txt, log.txt -ErrorAction SilentlyContinue; (New-Object -ComObject Shell.Application).MinimizeAll(); Wait 1
$o = $null; if ($Kind -eq 'through') { $o = New-Object Over 0x080000A0 } elseif ($Kind -eq 'solid') { $o = New-Object Over 0x08000080 } elseif ($Kind -eq 'nvidia') { $o = New-Object Over 0x08180080 }; if ($o) { $o.Show(); Wait 1 }
$p = Start-Process .\WaveDesk.exe -PassThru; Wait 14; "measure ${Kind}: Windows says state $([W]::State())"
if ($Kind -ne 'none') {      # the same question WaveDesk asks, with the answer Windows gave on a laptop with the NVIDIA overlay
    $f = [Reflection.Assembly]::LoadFrom("$here\WaveDesk.exe").GetType('Program').GetMethod('Full', [Reflection.BindingFlags]'Static,NonPublic', $null, [type[]]@([int], [IntPtr]), $null); if ($f) { Check 'an overlay in front is not a full-screen app' (-not $f.Invoke($null, @(2, $o.Handle))); $g = New-Object Windows.Forms.Form; $g.FormBorderStyle = 'None'; $g.StartPosition = 'Manual'; $g.Bounds = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $g.Show(); Check 'a real full-screen window still is' ($f.Invoke($null, @(2, $g.Handle))); $g.Close(); Wait 1 } else { Check 'an overlay in front is not a full-screen app' $false } }
$w = [W]::FindWindow([NullString]::Value, 'WaveDesk background'); Check 'the first-start window opens' ($w -ne [IntPtr]::Zero -and [W]::IsWindowVisible($w)); (Snap 'first').Dispose()
# then as if the questions were answered: does the dock come, does the picture move, can a widget be dragged?
Start-Process .\WaveDesk.exe '--quit' -Wait; Wait 3; Set-Content settings.txt "welcomed=1`r`nbg=waves`r`ntheme=night" -Encoding ascii; $p = Start-Process .\WaveDesk.exe -PassThru; Wait 7; $a = Snap 'ready'; $old = Get-Content widgets.txt -ErrorAction SilentlyContinue
Park; $m1 = Snap 'hand1'; Wait 3; $m2 = Snap 'hand2'; $n = 0; for ($x = 90; $x -lt 240; $x += 2) { for ($y = 45; $y -lt 185; $y += 2) { if ($m1.GetPixel($x, $y) -ne $m2.GetPixel($x, $y)) { $n++ } } }; "measure ${Kind}: $n points of the clock moved in 3 seconds"; Check 'the desktop keeps moving' ($n -gt 15)
$dark = $a.GetPixel(500, 300); Check 'the background shows' ($dark.R + $dark.G + $dark.B -lt 330 -and $dark.G -lt 90)
if ($Kind -ne 'solid') { Drag 165 115 470 115; $b = Snap 'dragged'; $n = 0; for ($x = 100; $x -lt 240; $x += 6) { for ($y = 50; $y -lt 180; $y += 6) { $q = $a.GetPixel($x, $y); $r = $b.GetPixel($x, $y); if ([Math]::Abs($q.R - $r.R) + [Math]::Abs($q.G - $r.G) -gt 60) { $n++ } } }; "measure ${Kind}: $n of 528 points changed where the clock was; $((Get-Content widgets.txt -ErrorAction SilentlyContinue | Select-Object -First 3) -join ' ; ')"; Check 'a widget can be dragged' ($n -gt 120) }
Start-Process .\WaveDesk.exe '--quit' -Wait; if ($o) { $o.Close() }; Wait 2; if (Test-Path log.txt) { 'log:'; Get-Content log.txt -TotalCount 12 }; exit $bad
