$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "=== 1. Build giao dien WebUI (React + Tailwind CSS) ===" -ForegroundColor Cyan
Push-Location (Join-Path $root "src\DienChiNhanh.WebUI")
try {
    if (-not (Test-Path "node_modules")) {
        npm install --no-audit --no-fund
        if ($LASTEXITCODE -ne 0) { throw "npm install that bai." }
    }
    npm run build
    if ($LASTEXITCODE -ne 0) { throw "npm run build that bai." }
}
finally {
    Pop-Location
}

$localDbConfig = Join-Path $env:LOCALAPPDATA "DienChiNhanh\db-config.json"
$embeddedConfigTarget = Join-Path $root "src\DienChiNhanh.Desktop\Assets\default-db-config.json"
if (Test-Path $localDbConfig) {
    Copy-Item -Path $localDbConfig -Destination $embeddedConfigTarget -Force
    $cfgObj = Get-Content $embeddedConfigTarget -Raw | ConvertFrom-Json
    Write-Host "=== Da nhung cau hinh SQL Server mac dinh vao .exe: $($cfgObj.Server) / $($cfgObj.Database) ===" -ForegroundColor Yellow
}

Write-Host "=== 2. Build & Kiem thu tu dong toan bo Solution ===" -ForegroundColor Cyan
Push-Location $root
try {
    dotnet build DienChiNhanh.sln -c Release
    if ($LASTEXITCODE -ne 0) { throw "dotnet build that bai." }

    dotnet test DienChiNhanh.sln -c Release --no-build --verbosity normal
    if ($LASTEXITCODE -ne 0) { throw "dotnet test that bai." }

    $publishDir = Join-Path $root "artifacts\publish"
    if (Test-Path $publishDir) {
        Remove-Item -Path $publishDir -Recurse -Force
    }

    Write-Host "=== 3. Dong goi Single-File .EXE (win-x64 self-contained) ===" -ForegroundColor Cyan
    dotnet publish "src\DienChiNhanh.Desktop\DienChiNhanh.Desktop.csproj" `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        -p:AllowedReferenceRelatedFileExtensions=none `
        -o $publishDir
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish that bai." }

    Write-Host "=== Hoan tat! Tep .exe da san sang tai: ===" -ForegroundColor Green
    Get-ChildItem $publishDir | Format-Table Name, Length, LastWriteTime
}
finally {
    Pop-Location
}
