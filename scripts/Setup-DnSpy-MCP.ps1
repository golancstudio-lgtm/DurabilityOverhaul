# Setup DnSpy MCP Server Extension for Bannerlord DLL exploration
# Uses: https://github.com/AgentSmithers/DnSpy-MCPserver-Extension
# Your dnSpy: E:\dnSpy-net-win64

$ErrorActionPreference = "Stop"
$DnSpyPath = "E:\dnSpy-net-win64"
$ExtensionDir = "E:\DnSpy-MCP-Extension"
$ReleaseZip = "https://github.com/AgentSmithers/DnSpy-MCPserver-Extension/releases/download/v1.1/net48.zip"
$ZipPath = "$env:TEMP\DnSpy-MCP-net48.zip"

Write-Host "DnSpy MCP Extension Setup" -ForegroundColor Cyan
Write-Host "========================" -ForegroundColor Cyan

# 1. Check dnSpy exists
if (-not (Test-Path "$DnSpyPath\dnSpy.exe")) {
    Write-Host "ERROR: dnSpy not found at $DnSpyPath" -ForegroundColor Red
    exit 1
}
Write-Host "[OK] dnSpy found at $DnSpyPath" -ForegroundColor Green

# 2. Download release if needed
if (-not (Test-Path $ExtensionDir) -or -not (Test-Path "$ExtensionDir\Example1.Extension.x.dll")) {
    Write-Host "Downloading MCP extension (net48.zip)..." -ForegroundColor Yellow
    New-Item -ItemType Directory -Force -Path $ExtensionDir | Out-Null
    Invoke-WebRequest -Uri $ReleaseZip -OutFile $ZipPath -UseBasicParsing

    Write-Host "Extracting to $ExtensionDir ..." -ForegroundColor Yellow
    Expand-Archive -Path $ZipPath -DestinationPath (Split-Path $ExtensionDir -Parent) -Force
    $extracted = Join-Path (Split-Path $ExtensionDir -Parent) "net48"
    if (Test-Path $extracted) {
        if (Test-Path $ExtensionDir) { Remove-Item $ExtensionDir -Recurse -Force }
        Rename-Item -Path $extracted -NewName (Split-Path $ExtensionDir -Leaf)
    }
    Remove-Item $ZipPath -Force -ErrorAction SilentlyContinue
    Write-Host "[OK] Extension extracted to $ExtensionDir" -ForegroundColor Green
} else {
    Write-Host "[OK] Extension already present at $ExtensionDir" -ForegroundColor Green
}

# 3. Ensure System.Web* DLLs are in extension dir (MCP server JSON serialization needs them; not in release zip)
$netFx = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
foreach ($dll in @("System.Web.dll", "System.Web.Extensions.dll", "System.Web.Extensions.Design.dll")) {
    $src = Join-Path $netFx $dll
    if (Test-Path $src) {
        Copy-Item $src -Destination $ExtensionDir -Force
        Write-Host "[OK] Copied $dll to extension dir" -ForegroundColor Green
    }
}

# 4. Print run instructions
Write-Host ""
Write-Host "Run dnSpy with the MCP extension (as Administrator for port 3003):" -ForegroundColor Cyan
Write-Host '  & "' -NoNewline
Write-Host "$DnSpyPath\dnSpy.exe" -NoNewline -ForegroundColor White
Write-Host "`" --extension-directory `"$ExtensionDir`"" -ForegroundColor White
Write-Host ""
Write-Host "Then:" -ForegroundColor Cyan
Write-Host "  1. File -> Open and load Bannerlord DLLs (e.g. TaleWorlds.* from game Modules)."
Write-Host "  2. Click OK when the MCP message box appears."
Write-Host "  3. MCP server listens on http://localhost:3003 (SSE)."
Write-Host "  4. For Cursor/Claude STDIO use the bridge: https://github.com/AgentSmithers/MCPProxy-STDIO-to-SSE"
Write-Host ""

# Optional: launch now (uncomment to auto-launch)
# Start-Process -FilePath "$DnSpyPath\dnSpy.exe" -ArgumentList "--extension-directory `"$ExtensionDir`"" -Verb RunAs
