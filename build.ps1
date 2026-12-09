param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$Run
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root 'CyberLifeTerminal.csproj'

# 优先使用用户级安装的 .NET SDK，其次使用 PATH 中的 dotnet
$dotnet = Join-Path $env:USERPROFILE '.dotnet\dotnet.exe'
if (-not (Test-Path $dotnet)) {
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $cmd) {
        throw '未找到 dotnet。请先安装 .NET 8 SDK：https://dotnet.microsoft.com/download/dotnet/8.0'
    }
    $dotnet = $cmd.Source
}

Write-Host "使用 SDK: $dotnet"
& $dotnet build $project -c $Configuration -p:Platform=x64
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$exe = Join-Path $root "bin\x64\$Configuration\net8.0-windows10.0.19041.0\win-x64\NETWATCH.exe"
if (-not (Test-Path $exe)) {
    throw "构建成功但未找到可执行文件：$exe"
}

Write-Host "构建完成: $exe"
if ($Run) {
    Start-Process $exe
}
