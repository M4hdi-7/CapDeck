# Builds CapDeck from source and installs it to %LOCALAPPDATA%\Programs\CapDeck (needs the .NET 10 SDK).
#   .\install.ps1                     install (or update) and start it
#   .\install.ps1 -StartWithWindows   also start it when you sign in
# Settings and buttons in %APPDATA%\CapDeck are kept.
param([switch]$StartWithWindows)
$ErrorActionPreference = 'Stop'

$dest = Join-Path $env:LOCALAPPDATA 'Programs\CapDeck'
$exe = Join-Path $dest 'CapDeck.exe'
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'

# Stop a running copy (CapDeck was called PhoneDeck before 1.0).
Get-Process CapDeck, PhoneDeck -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

dotnet publish (Join-Path $PSScriptRoot 'src\CapDeck.csproj') -c Release -o $dest --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }

# Coming from PhoneDeck: keep "start with Windows" if it was on, and remove the old copy.
# (CapDeck moves the old settings folder itself on its first start.)
$old = Join-Path $env:LOCALAPPDATA 'Programs\PhoneDeck'
if ((Get-ItemProperty $run -Name PhoneDeck -ErrorAction SilentlyContinue)) {
    Remove-ItemProperty $run -Name PhoneDeck
    $StartWithWindows = $true
}
if (Test-Path $old) { Remove-Item $old -Recurse -Force -ErrorAction SilentlyContinue }

if ($StartWithWindows) {
    Set-ItemProperty $run -Name CapDeck -Value "`"$exe`""
    'CapDeck will start when you sign in.'
}

# The phone connects over Wi-Fi, so Windows must let CapDeck accept connections. Add a rule once (asks for admin).
$allowed = Get-NetFirewallApplicationFilter -Program $exe -ErrorAction SilentlyContinue |
    Get-NetFirewallRule -ErrorAction SilentlyContinue | Where-Object { $_.Enabled -eq 'True' -and $_.Direction -eq 'Inbound' -and $_.Action -eq 'Allow' }
if (-not $allowed) {
    'Windows will ask for permission to let the phone reach CapDeck on this network.'
    $cmd = "Get-NetFirewallApplicationFilter -Program '$exe' -ErrorAction SilentlyContinue | Get-NetFirewallRule | Remove-NetFirewallRule; " +
           "New-NetFirewallRule -DisplayName 'CapDeck' -Direction Inbound -Program '$exe' -Protocol TCP -Action Allow -Profile Any | Out-Null; " +
           "Get-NetFirewallApplicationFilter -Program '$old\PhoneDeck.exe' -ErrorAction SilentlyContinue | Get-NetFirewallRule | Remove-NetFirewallRule"
    try { Start-Process powershell -Verb RunAs -Wait -WindowStyle Hidden -ArgumentList '-NoProfile', '-Command', $cmd }
    catch { 'Skipped. If the phone cannot connect, allow CapDeck in Windows Security > Firewall > Allow an app.' }
}

Start-Process $exe
"CapDeck installed to $dest and started."
