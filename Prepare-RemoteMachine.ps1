#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Prepares a Windows home/workgroup machine to accept Remote Control connections.
.DESCRIPTION
    Run this script once on each target machine. It enables SSH, PowerShell
    Remoting, admin share access, WMI, and Remote Registry so that
    RemoteControl.exe can connect to this machine from another PC on the network.
	
	How to run it
	Open PowerShell as Administrator on each home machine and run:
	Set-ExecutionPolicy Bypass -Scope Process -Force && .\Prepare-RemoteMachine.ps1
#>

$ErrorActionPreference = "Stop"

function Write-Step {
    param([string]$Message)
    Write-Host "`n>> $Message" -ForegroundColor Cyan
}

function Write-Ok {
    param([string]$Message)
    Write-Host "   OK  $Message" -ForegroundColor Green
}

function Write-Warn {
    param([string]$Message)
    Write-Host "   WARN  $Message" -ForegroundColor Yellow
}

$results = [ordered]@{}

# ── 1. OpenSSH Server ────────────────────────────────────────────────────────

Write-Step "Installing OpenSSH Server..."
try {
    $cap = Get-WindowsCapability -Online -Name OpenSSH.Server~~~~0.0.1.0
    if ($cap.State -ne "Installed") {
        Add-WindowsCapability -Online -Name OpenSSH.Server~~~~0.0.1.0 | Out-Null
        Write-Ok "OpenSSH Server installed."
    } else {
        Write-Ok "OpenSSH Server already installed."
    }
    $results["OpenSSH Install"] = "OK"
} catch {
    Write-Warn "Could not install OpenSSH Server: $_"
    $results["OpenSSH Install"] = "FAILED: $_"
}

Write-Step "Starting OpenSSH Server (sshd)..."
try {
    Set-Service -Name sshd -StartupType Automatic
    Start-Service -Name sshd
    Write-Ok "sshd running and set to Automatic."
    $results["OpenSSH Service"] = "OK"
} catch {
    Write-Warn "Could not start sshd: $_"
    $results["OpenSSH Service"] = "FAILED: $_"
}

# ── 2. PowerShell Remoting (WinRM) ───────────────────────────────────────────

Write-Step "Enabling PowerShell Remoting..."
try {
    Enable-PSRemoting -Force -SkipNetworkProfileCheck | Out-Null
    Write-Ok "PowerShell Remoting enabled."
    $results["PSRemoting"] = "OK"
} catch {
    Write-Warn "Could not enable PSRemoting: $_"
    $results["PSRemoting"] = "FAILED: $_"
}

Write-Step "Setting WinRM TrustedHosts to accept all hosts..."
try {
    Set-Item WSMan:\localhost\Client\TrustedHosts -Value "*" -Force
    Write-Ok "TrustedHosts set to *"
    $results["TrustedHosts"] = "OK"
} catch {
    Write-Warn "Could not set TrustedHosts: $_"
    $results["TrustedHosts"] = "FAILED: $_"
}

# ── 3. UAC remote restriction ────────────────────────────────────────────────

Write-Step "Enabling admin share access for local accounts (LocalAccountTokenFilterPolicy)..."
try {
    $regPath = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"
    Set-ItemProperty -Path $regPath -Name LocalAccountTokenFilterPolicy -Value 1 -Type DWord
    Write-Ok "LocalAccountTokenFilterPolicy = 1"
    $results["UAC Token Policy"] = "OK"
} catch {
    Write-Warn "Could not set LocalAccountTokenFilterPolicy: $_"
    $results["UAC Token Policy"] = "FAILED: $_"
}

# ── 4. Firewall rules ────────────────────────────────────────────────────────

Write-Step "Enabling File and Printer Sharing firewall rules..."
try {
    netsh advfirewall firewall set rule group="File and Printer Sharing" new enable=yes | Out-Null
    Write-Ok "File and Printer Sharing enabled."
    $results["Firewall: File Sharing"] = "OK"
} catch {
    Write-Warn "Could not enable File and Printer Sharing: $_"
    $results["Firewall: File Sharing"] = "FAILED: $_"
}

Write-Step "Enabling WMI firewall rules..."
try {
    netsh advfirewall firewall set rule group="Windows Management Instrumentation (WMI)" new enable=yes | Out-Null
    Write-Ok "WMI firewall rules enabled."
    $results["Firewall: WMI"] = "OK"
} catch {
    Write-Warn "Could not enable WMI rules: $_"
    $results["Firewall: WMI"] = "FAILED: $_"
}

Write-Step "Enabling Remote Service Management firewall rules..."
try {
    netsh advfirewall firewall set rule group="Remote Service Management" new enable=yes | Out-Null
    Write-Ok "Remote Service Management enabled."
    $results["Firewall: Remote Service Mgmt"] = "OK"
} catch {
    Write-Warn "Could not enable Remote Service Management: $_"
    $results["Firewall: Remote Service Mgmt"] = "FAILED: $_"
}

# ── 5. Remote Registry ───────────────────────────────────────────────────────

Write-Step "Setting Remote Registry service to Manual start..."
try {
    Set-Service -Name RemoteRegistry -StartupType Manual
    Write-Ok "Remote Registry set to Manual (RemoteControl will start it as needed)."
    $results["Remote Registry"] = "OK"
} catch {
    Write-Warn "Could not configure Remote Registry: $_"
    $results["Remote Registry"] = "FAILED: $_"
}

# ── Summary ──────────────────────────────────────────────────────────────────

Write-Host "`n────────────────────────────────────────" -ForegroundColor DarkGray
Write-Host " Setup Summary" -ForegroundColor White
Write-Host "────────────────────────────────────────" -ForegroundColor DarkGray

$allOk = $true
foreach ($key in $results.Keys) {
    $val = $results[$key]
    if ($val -eq "OK") {
        Write-Host "  [OK]     $key" -ForegroundColor Green
    } else {
        Write-Host "  [FAILED] $key — $val" -ForegroundColor Red
        $allOk = $false
    }
}

Write-Host "────────────────────────────────────────" -ForegroundColor DarkGray

if ($allOk) {
    Write-Host "`nThis machine is ready for Remote Control connections." -ForegroundColor Green
} else {
    Write-Host "`nSome steps failed. Review the warnings above." -ForegroundColor Yellow
}

Write-Host "`nNote: Make sure the connecting machine uses the same local admin" -ForegroundColor DarkGray
Write-Host "      username and password as an account on this machine." -ForegroundColor DarkGray
Write-Host ""
