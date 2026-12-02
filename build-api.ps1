$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "=== 1. Kiem tra Build Web API (DienChiNhanh.Api) ===" -ForegroundColor Cyan
Push-Location $root
try {
    dotnet build "src\DienChiNhanh.Api\DienChiNhanh.Api.csproj" -c Release
    if ($LASTEXITCODE -ne 0) { throw "dotnet build DienChiNhanh.Api that bai." }

    $publishDir = Join-Path $root "artifacts\publish-api"
    if (Test-Path $publishDir) {
        Remove-Item -Path $publishDir -Recurse -Force
    }

    Write-Host "=== 2. Dong goi Web API Single-File .EXE (win-x64 self-contained) ===" -ForegroundColor Cyan
    dotnet publish "src\DienChiNhanh.Api\DienChiNhanh.Api.csproj" `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        -o $publishDir
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish DienChiNhanh.Api that bai." }

    Write-Host "=== Hoan tat! Tep DienChiNhanh.Api.exe da san sang tai: ===" -ForegroundColor Green
    Get-ChildItem $publishDir | Format-Table Name, Length, LastWriteTime
}
finally {
    Pop-Location
}
