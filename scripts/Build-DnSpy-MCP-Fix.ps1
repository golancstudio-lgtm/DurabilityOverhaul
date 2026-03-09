# Build DnSpy MCP extension from PR #16 fix branch (fixes SSE/bridge crash)
# See: https://github.com/AgentSmithers/DnSpy-MCPserver-Extension/issues/15
#      https://github.com/AgentSmithers/DnSpy-MCPserver-Extension/pull/16

$ErrorActionPreference = "Stop"
$BuildDir = "E:\DnSpy-MCP-Build"
$ExtensionDir = "E:\DnSpy-MCP-Extension"
$ForkUrl = "https://github.com/p0px/DnSpy-MCPserver-Extension.git"
$FixBranch = "fix/migrate-json"

Write-Host "DnSpy MCP: build extension from fix branch (PR #16)" -ForegroundColor Cyan
Write-Host "=====================================================" -ForegroundColor Cyan

# 1. Clone or update repo and checkout fix branch
if (-not (Test-Path $BuildDir)) {
    Write-Host "Cloning $ForkUrl ..." -ForegroundColor Yellow
    git clone $ForkUrl $BuildDir
    if ($LASTEXITCODE -ne 0) { exit 1 }
} else {
    Write-Host "Fetching latest in $BuildDir ..." -ForegroundColor Yellow
    Push-Location $BuildDir
    git fetch origin
    Pop-Location
}
Push-Location $BuildDir
git checkout $FixBranch
if ($LASTEXITCODE -ne 0) { exit 1 }
# Submodules (ICSharpCode.TreeView, ILSpy.Decompiler, dnSpy.Images, etc.) are required to build
Write-Host "Initializing git submodules (required for build) ..." -ForegroundColor Yellow
git submodule update --init --recursive
if ($LASTEXITCODE -ne 0) { exit 1 }
Pop-Location

# 2. Find MSBuild (not on PATH by default)
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = $null
if (Test-Path $vswhere) {
    $vsPath = & $vswhere -latest -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe 2>$null | Select-Object -First 1
    if ($vsPath) { $msbuild = $vsPath }
}
if (-not $msbuild) {
    foreach ($path in @(
        "${env:ProgramFiles}\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles}\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles}\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles}\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe"
    )) {
        if (Test-Path $path) { $msbuild = $path; break }
    }
}
if (-not $msbuild) {
    Write-Host "MSBuild not found. Install Visual Studio 2022 or Build Tools with .NET desktop build workload, or run this script from 'Developer PowerShell for VS'." -ForegroundColor Red
    exit 1
}
Write-Host "Using MSBuild: $msbuild" -ForegroundColor Gray

# 3. Build extension and its deps (main dnSpy app has build errors; extension references dnSpy.Roslyn from main app output dir)
Write-Host "Building dependencies and Example1.Extension (Debug, net48); this may take several minutes ..." -ForegroundColor Yellow
Push-Location $BuildDir
$env:PATH = (Join-Path (Split-Path $msbuild -Parent) ";$env:PATH")

# Restore entire solution first so multi-target projects (net48 + netstandard2.0) get full restore
& $msbuild -v:m -m -t:Restore dnSpy.sln
if ($LASTEXITCODE -ne 0) {
    Pop-Location
    Write-Host "Solution restore failed." -ForegroundColor Red
    exit 1
}
# Extension expects dnSpy.Roslyn.dll (and contracts) in dnSpy\dnSpy\bin\Debug\net48; ICSharpCode.TreeView from Libraries path.
# Build contracts, Roslyn, TreeView one by one; do not force TargetFramework so multi-tfm projects restore/build all targets.
$deps = @(
    "dnSpy\dnSpy.Contracts.DnSpy\dnSpy.Contracts.DnSpy.csproj",
    "dnSpy\Roslyn\dnSpy.Roslyn\dnSpy.Roslyn.csproj",
    "Libraries\ICSharpCode.TreeView\ICSharpCode.TreeView.csproj"
)
foreach ($proj in $deps) {
    & $msbuild -v:m -m -t:Build -p:Configuration=Debug $proj
    if ($LASTEXITCODE -ne 0) {
        Pop-Location
        Write-Host "Dependency build failed: $proj" -ForegroundColor Red
        exit 1
    }
}
$mainOutDir = "dnSpy\dnSpy\bin\Debug\net48"
$roslynOut = "dnSpy\Roslyn\dnSpy.Roslyn\bin\Debug\net48"
$contractsOut = "dnSpy\dnSpy.Contracts.DnSpy\bin\Debug\net48"
if (-not (Test-Path $mainOutDir)) { New-Item -ItemType Directory -Path $mainOutDir -Force | Out-Null }
foreach ($dir in @($contractsOut, $roslynOut)) {
    if (Test-Path $dir) {
        Get-ChildItem $dir -Filter "*.dll" -ErrorAction SilentlyContinue | ForEach-Object { Copy-Item $_.FullName -Destination $mainOutDir -Force }
    }
}

$extProj = "Extensions\Examples\Example1.Extension\Example1.Extension.csproj"
& $msbuild -v:m -m -t:Build -p:Configuration=Debug $extProj
if ($LASTEXITCODE -ne 0) {
    Pop-Location
    Write-Host "Extension build failed. Ensure Visual Studio / MSBuild and .NET Framework 4.8 are installed." -ForegroundColor Red
    exit 1
}
Pop-Location

# 4. Locate extension output (we built Debug)
$extOut = Join-Path $BuildDir "Extensions\Examples\Example1.Extension\bin\Debug\net48"
if (-not (Test-Path (Join-Path $extOut "Example1.Extension.x.dll"))) {
    $extOut = Join-Path $BuildDir "Extensions\Examples\Example1.Extension\bin\Release\net48"
}
if (-not (Test-Path (Join-Path $extOut "Example1.Extension.x.dll"))) {
    Write-Host "Extension output not found under Extensions\Examples\Example1.Extension\bin" -ForegroundColor Red
    exit 1
}

# 5. Deploy to extension dir
if (-not (Test-Path $ExtensionDir)) {
    Write-Host "Creating $ExtensionDir (run Setup-DnSpy-MCP.ps1 first to get base DLLs)." -ForegroundColor Yellow
    New-Item -ItemType Directory -Path $ExtensionDir -Force | Out-Null
}
Copy-Item (Join-Path $extOut "Example1.Extension.x.dll") -Destination $ExtensionDir -Force
Copy-Item (Join-Path $extOut "Example1.Extension.x.pdb") -Destination $ExtensionDir -Force -ErrorAction SilentlyContinue
Get-ChildItem $extOut -Filter "*.dll" | Where-Object { $_.Name -match "System\.(Text\.Json|Buffers|Memory|Numerics)" } | ForEach-Object {
    Copy-Item $_.FullName -Destination $ExtensionDir -Force
    Write-Host "  Copied $($_.Name)" -ForegroundColor Green
}
Write-Host "[OK] Fixed extension deployed to $ExtensionDir" -ForegroundColor Green
Write-Host "Start dnSpy with: & `"E:\dnSpy-net-win64\dnSpy.exe`" --extension-directory `"$ExtensionDir`"" -ForegroundColor Cyan
