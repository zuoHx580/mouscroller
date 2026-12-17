$ErrorActionPreference = "Stop"

$installerDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $installerDir
$project = Join-Path $root "ScrollSwitch.csproj"
$iss = Join-Path $installerDir "ScrollSwitch.iss"
$dist = Join-Path $root "dist"
$staging = Join-Path $env:TEMP "mouscroller-publish-win-x64"

$programFilesX86 = [Environment]::GetEnvironmentVariable("ProgramFiles(x86)")
$dotnet = @(
    (Join-Path $env:ProgramFiles "dotnet\dotnet.exe"),
    (Join-Path $programFilesX86 "dotnet\dotnet.exe")
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $dotnet) {
    throw "找不到 .NET SDK。请先安装 .NET 10 SDK。"
}

$localPrograms = [Environment]::GetFolderPath("LocalApplicationData")
$iscc = @(
    (Join-Path $programFilesX86 "Inno Setup 6\ISCC.exe"),
    (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe"),
    (Join-Path $localPrograms "Programs\Inno Setup 6\ISCC.exe")
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $iscc) {
    throw "找不到 Inno Setup 6。请先安装 JRSoftware.InnoSetup。"
}

$version = "1.0.1"
$csprojText = [System.IO.File]::ReadAllText($project, [System.Text.UTF8Encoding]::new($false))
if ($csprojText -match '<Version>([^<]+)</Version>') {
    $version = $Matches[1].Trim()
}

if (Test-Path $staging) {
    Remove-Item $staging -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $dist | Out-Null

Write-Host "正在发布自包含程序 $version ..."
& $dotnet publish $project -c Release -r win-x64 --self-contained true `
    -p:PublishReadyToRun=true `
    -p:SatelliteResourceLanguages=zh-Hans `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -o $staging
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish 失败，退出码 $LASTEXITCODE"
}

$exe = Join-Path $staging "mouscroller.exe"
if (-not (Test-Path $exe)) {
    throw "发布目录里没有 mouscroller.exe"
}

$publishDir = ($staging -replace '\\', '/')
Write-Host "正在编译安装程序 ..."
& $iscc "/DMyAppVersion=$version" "/DPublishDir=$publishDir" $iss
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup 编译失败，退出码 $LASTEXITCODE"
}

Remove-Item $staging -Recurse -Force
$setup = Join-Path $dist "mouscroller-$version.exe"
if (-not (Test-Path $setup)) {
    throw "没有找到安装程序：$setup"
}

Write-Host "完成：$setup"
