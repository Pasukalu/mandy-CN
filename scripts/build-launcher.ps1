# 使用 Windows 10/11 自带的 .NET Framework 4 编译器 (csc.exe) 构建 Mandy 简体中文启动器，
# 无需安装 Python 或其他桌面框架。
#
# 用法：
#   .\scripts\build-launcher.ps1             仅编译 Mandy.exe（输出到 target\launcher\Mandy.exe 与仓库根目录）
#   .\scripts\build-launcher.ps1 -LocalDlss  同时编译本机专用的 D3D12 运行时（若已下载 d3d12\nvidia-sdk\DLSS 则自动编入 DLSS）
#   .\scripts\build-launcher.ps1 -Package    额外构建不含任何 NVIDIA 闭源库与本机路径的干净 GPL-3.0 发行包
#                                            输出到 target\mandy-windows-x64 与 target\mandy-windows-x64.zip
param(
    [switch]$Package,
    [switch]$LocalDlss
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$repo = Split-Path $PSScriptRoot -Parent
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "未找到 $csc（Windows .NET Framework 4 C# 编译器）。"
}

$out = Join-Path $repo 'target\launcher'
New-Item -ItemType Directory -Force $out | Out-Null
$exe = Join-Path $out 'Mandy.exe'
$src = Join-Path $repo 'launcher\MandyLauncher.cs'

& $csc -nologo -utf8output -codepage:65001 -target:winexe -platform:x64 -optimize+ `
    "-out:$exe" -r:System.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll $src
if ($LASTEXITCODE -ne 0) { throw 'Mandy.exe 启动器编译失败' }

Copy-Item $exe (Join-Path $repo 'Mandy.exe') -Force
Write-Host "已编译启动器: $exe"
Write-Host "已同步到根目录: $(Join-Path $repo 'Mandy.exe')"

if ($LocalDlss) {
    Write-Host '正在构建本机 D3D12 运行时（若已存在 nvidia-sdk\DLSS 将自动开启 DLSS 支持）...'
    & (Join-Path $repo 'd3d12\scripts\build-nvidia.ps1')
    if ($LASTEXITCODE -ne 0) { throw '本机 D3D12 运行时编译失败' }
}

if ($Package) {
    $d3d12 = Join-Path $repo 'd3d12'
    $pkgTargetDir = Join-Path $repo 'target\dist-pkg'
    # 遵循 GPL-3.0 与上游 build-nvidia.ps1 许可说明：公开发行包仅链接开源依赖（diagnostics,mimalloc），
    # 不链接 NVIDIA 闭源 nvsdk_ngx_d.lib；且通过 --remap-path-prefix 去除本机目录路径。
    $env:RUSTFLAGS = "--remap-path-prefix=$($env:USERPROFILE)=~ --remap-path-prefix=$repo=."
    Push-Location $d3d12
    $ErrorActionPreference = 'Continue'
    try {
        & cargo build --locked --profile diag -p leonida --features diagnostics,mimalloc --target-dir $pkgTargetDir
        $built = $LASTEXITCODE
    } finally {
        Pop-Location
        Remove-Item Env:RUSTFLAGS -ErrorAction SilentlyContinue
        $ErrorActionPreference = 'Stop'
        $ProgressPreference = 'SilentlyContinue'
    }
    if ($built -ne 0) { throw '公开发行版 leonida.exe 编译失败' }

    $leonidaExe = Join-Path $pkgTargetDir 'diag\leonida.exe'
    $dir = Join-Path $repo 'target\mandy-windows-x64'
    Remove-Item -Recurse -Force $dir -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Force `
        $dir, `
        (Join-Path $dir 'scripts'), `
        (Join-Path $dir 'd3d12\scripts'), `
        (Join-Path $dir 'd3d12\target\diag') | Out-Null

    Copy-Item $exe $dir
    Copy-Item (Join-Path $repo 'launcher\README_CN.txt') (Join-Path $dir 'README.txt')
    Copy-Item (Join-Path $repo 'LICENSE') $dir
    Copy-Item (Join-Path $repo 'scripts\play-d3d12.ps1') (Join-Path $dir 'scripts')
    Copy-Item $leonidaExe (Join-Path $dir 'd3d12\target\diag\leonida.exe')
    Set-Content -Path (Join-Path $dir 'd3d12\target\diag\built-with.txt') -Value 'diagnostics,mimalloc' -Encoding ascii

    Copy-Item (Join-Path $d3d12 'Get-NVIDIA-DLSS.cmd') (Join-Path $dir 'd3d12')
    Copy-Item (Join-Path $d3d12 'Get-D3D12.cmd') (Join-Path $dir 'd3d12')
    foreach ($s in 'play-nvidia.ps1', 'build-nvidia.ps1', 'get-nvidia-sdks.ps1', 'get-d3d12.ps1', 'rt_off_hashes.txt') {
        $p = Join-Path $d3d12 "scripts\$s"
        if (Test-Path $p) { Copy-Item $p (Join-Path $dir 'd3d12\scripts') }
    }

    $zip = "$dir.zip"
    Remove-Item $zip -ErrorAction SilentlyContinue
    Compress-Archive -Path (Join-Path $dir '*') -DestinationPath $zip
    Write-Host "`n打包完成：$zip"
    Get-ChildItem $dir, $zip | Where-Object { -not $_.PSIsContainer } | ForEach-Object {
        '{0,12:N0}  {1}  {2}' -f $_.Length, (Get-FileHash $_.FullName -Algorithm SHA256).Hash, $_.Name
    }
    $binHash = Get-FileHash (Join-Path $dir 'd3d12\target\diag\leonida.exe') -Algorithm SHA256
    '{0,12:N0}  {1}  {2}' -f (Get-Item (Join-Path $dir 'd3d12\target\diag\leonida.exe')).Length, $binHash.Hash, 'd3d12\target\diag\leonida.exe'
}
