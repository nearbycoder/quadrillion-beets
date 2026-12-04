# Installs the packaged app on this Windows machine, starts it, and saves a picture of the screen and the game's log in test/.
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force test | Out-Null
reg add HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock /t REG_DWORD /f /v AllowDevelopmentWithoutDevLicense /d 1 | Out-Null
$pkg = Get-ChildItem build/package -Recurse -Include *.msix, *.appx | Where-Object FullName -NotMatch '\\Dependencies\\' | Select-Object -First 1
$deps = Get-ChildItem build/package -Recurse -Include *.msix, *.appx | Where-Object FullName -Match '\\Dependencies\\x64\\' | Select-Object -ExpandProperty FullName
$cer = Get-ChildItem build/package -Recurse -Filter *.cer | Select-Object -First 1
if ($cer) { Import-Certificate -FilePath $cer.FullName -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null }
"Installing $($pkg.Name)"
powershell.exe -NoProfile -Command "Add-AppxPackage -Path '$($pkg.FullName)' $(if ($deps) { "-DependencyPath '" + ($deps -join "','") + "'" }); (Get-AppxPackage BeetFarm.QuadrillionBeets).PackageFamilyName" | Tee-Object -Variable out
$family = ($out | Select-Object -Last 1).Trim()
Start-Process explorer.exe "shell:AppsFolder\$family!App"
Start-Sleep 75
Get-Process | Where-Object { $_.Path -like '*WindowsApps*BeetFarm*' } | Format-Table Name, Id, @{ n = 'MB'; e = { [int]($_.WorkingSet64 / 1MB) } }
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$i = New-Object System.Drawing.Bitmap $b.Width, $b.Height
[System.Drawing.Graphics]::FromImage($i).CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size)
$i.Save("$pwd\test\screen.png")
Get-ChildItem "$env:LOCALAPPDATA\Packages\$family" -Recurse -Include *.log, *.txt, *.json -ErrorAction SilentlyContinue | Copy-Item -Destination test
Get-ChildItem test | ForEach-Object { "$($_.Length) $($_.Name)" }
Get-ChildItem test -Filter UnityPlayer.log | Get-Content -TotalCount 60
