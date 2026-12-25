# Installs the test build on a desktop with icons in odd places, lets WaveDesk change things, puts the desktop back and compares.
$bad = 0; md shots -Force | Out-Null; Add-Type -AssemblyName System.Windows.Forms, System.Drawing; $desk = [Environment]::GetFolderPath('Desktop'); $to = "$env:LOCALAPPDATA\Programs\WaveDesk"; $menu = "$env:APPDATA\Microsoft\Windows\Start Menu\Programs"
Add-Type 'using System; using System.Runtime.InteropServices; public static class W { [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t); [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l); }'
function Check($n, $ok) { if ($ok) { "OK $n" } else { "FAIL $n"; $script:bad = 1 } }
function Snap($n) { $b = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $i = New-Object Drawing.Bitmap $b.Width, $b.Height; [Drawing.Graphics]::FromImage($i).CopyFromScreen(0, 0, 0, 0, $i.Size); $i.Save("$pwd\shots\$n.png") }
function Icons { Remove-Item where.txt -ErrorAction SilentlyContinue; Start-Process .\WaveDesk.exe "--remember `"$pwd\where.txt`"" -Wait; @(Get-Content where.txt | Sort-Object) }
function Files { @(gci $desk -Recurse -Force | Where-Object Name -ne 'desktop.ini' | ForEach-Object { "$($_.FullName) $(if (-not $_.PSIsContainer) { (Get-FileHash $_.FullName).Hash })" } | Sort-Object) }
function Same($a, $b) { $d = Compare-Object $a $b; if ($d) { $d | Out-String | Write-Host }; -not $d }
(New-Object -ComObject Shell.Application).MinimizeAll(); $sh = New-Object -ComObject WScript.Shell
foreach ($n in 'Alpha', 'Beta', 'Gamma') { $l = $sh.CreateShortcut("$desk\$n.lnk"); $l.TargetPath = "$env:windir\notepad.exe"; $l.Arguments = $n; $l.Save() }; Set-Content "$desk\My notes.txt" 'mine'; md "$desk\My folder" -Force | Out-Null; Set-Content "$desk\My folder\a.txt" 'mine'; Set-Content "$desk\A game.url" "[InternetShortcut]`r`nURL=steam://rungameid/1"; sleep 2
$k = 0; $odd = Icons | ForEach-Object { $p = $_ -split "`t"; if ($p.Count -eq 3) { $k++; "$($p[0])`t$(60 + ($k * 137) % 800)`t$(20 + ($k * 91) % 560)" } else { "flags`t0" } }; Set-Content odd.txt $odd -Encoding utf8; Start-Process .\WaveDesk.exe "--restore `"$pwd\odd.txt`"" -Wait; sleep 1
$i0 = Icons; $f0 = Files; Snap '1-before'; "measure icons $($i0.Count - 1), files $($f0.Count)"; Check 'the odd places were really set' (@($i0 | Where-Object { $_ -match "\t60\+?" -or $odd -contains $_ }).Count -gt 5)
foreach ($round in 1, 2) {
    $p = Start-Process dist\WaveDesk-Setup.exe '/silent /nostart' -PassThru; [void]$p.WaitForExit(60000); Check "round ${round}: it installs and saves the desktop" ($p.ExitCode -eq 0 -and (Test-Path "$to\before\icons.txt"))
    Set-Content "$to\settings.txt" "welcomed=1`r`nbg=waves`r`ntaskbar=1`r`nfolders.made=1" -Encoding ascii; Start-Process "$to\WaveDesk.exe" "--folders `"$desk`"" -Wait; Remove-Item "$to\test-folders.txt" -ErrorAction SilentlyContinue; $made = @(gci $desk -Directory | Where-Object { Test-Path "$($_.FullName)\desktop.ini" }).Name
    # what a week of use does: a shortcut tidied away, one moved by hand, one thrown out, the icons lined up
    Move-Item "$desk\Alpha.lnk" "$desk\Tools\Alpha.lnk"; Add-Content "$to\moved-shortcuts.txt" "$desk\Tools\Alpha.lnk`t$desk\Alpha.lnk"; Add-Content "$to\sorted-shortcuts.txt" "$desk\Tools\Alpha.lnk"; Move-Item "$desk\Beta.lnk" "$desk\Tools\Beta.lnk"; Remove-Item "$desk\Gamma.lnk"; Start-Process "$to\WaveDesk.exe" '--arrange' -Wait
    if ($round -eq 2) { Set-Content "$desk\Tools\Mine.txt" 'keep me' }
    Start-Process "$to\WaveDesk.exe" '--awake'; sleep 9; "measure round ${round}: folders made $($made -join ', '), desktop changed $(-not (Same $i0 (Icons) 6>$null))"; Snap "$round-with-wavedesk"
    if ($round -eq 1) { [void][W]::PostMessage([W]::FindWindow([NullString]::Value, 'WaveDesk hotkey'), 0x8009, 0, [IntPtr](300 * 65536 + 500)); sleep 1.5; Snap '1-menu'; $u = Start-Process "$to\uninstall.exe" '/revert' -PassThru; sleep 3; Snap '1-window'; $u.Kill(); sleep 1 }
    $u = Start-Process "$to\uninstall.exe" '/revert /silent' -PassThru; [void]$u.WaitForExit(60000); sleep 6; $i1 = Icons; $f1 = Files; Snap "$round-after"; Check "round ${round}: it finishes" ($u.ExitCode -eq 0)
    if ($round -eq 2) { Check 'your own file in a WaveDesk folder is kept' ((Get-Content "$desk\Tools\Mine.txt" -ErrorAction SilentlyContinue) -eq 'keep me'); $i1 = @($i1 | Where-Object { $_ -notmatch '\\Tools\t' }); $f1 = @($f1 | Where-Object { $_ -notmatch '\\Tools( |\\Mine)' }) }
    Check "round ${round}: every icon is where it was" (Same $i0 $i1); Check "round ${round}: every file is the same" (Same $f0 $f1)
    Check "round ${round}: WaveDesk is gone" (-not (Test-Path $to) -and -not (Get-Process WaveDesk -ErrorAction SilentlyContinue) -and @(gci $menu -Recurse -Filter '*WaveDesk*').Count -eq 0 -and -not (gp 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').WaveDesk -and -not (Test-Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\WaveDesk'))
    if (Test-Path $to) { gci $to -Recurse | ForEach-Object FullName; Get-Content "$to\log.txt" -ErrorAction SilentlyContinue | Select-Object -First 12 }
}
exit $bad
