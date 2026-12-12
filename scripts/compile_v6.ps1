$repoRoot = Split-Path -Parent $PSScriptRoot
$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$netDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$icon = Join-Path $repoRoot "assets\prism.ico"
$src = Join-Path $repoRoot "src\WoW_RTX30_Manager_WPF_Refined.cs"
$tempOut = Join-Path $repoRoot "build\WoW_RTX20-30_帧生成管理.exe"

$payloadGz = Join-Path $repoRoot "payloads\rtx_encore_v2.7.0\winmm_encore.dll.gz"
$payloadJsonc = Join-Path $repoRoot "payloads\rtx_encore_v2.7.0\rtx_encore_default.jsonc"

foreach ($req in @($icon, $src, $payloadGz, $payloadJsonc)) {
    if (-not (Test-Path $req)) {
        Write-Error "Missing required build input: $req"
        exit 1
    }
}

$buildDir = Split-Path -Parent $tempOut
if (-not (Test-Path $buildDir)) { New-Item -ItemType Directory -Force -Path $buildDir | Out-Null }

$refs = @(
    "System.dll",
    "System.Core.dll",
    "System.Management.dll",
    "System.Drawing.dll",
    "System.Windows.Forms.dll",
    "System.Web.Extensions.dll",
    "$wpfDir\WindowsBase.dll",
    "$wpfDir\PresentationCore.dll",
    "$wpfDir\PresentationFramework.dll",
    "$netDir\System.Xaml.dll",
    "$netDir\System.IO.Compression.dll"
)

$refArgs = ($refs | ForEach-Object { "/r:`"$_`"" }) -join " "
$resArgs = "/resource:`"$payloadGz`",winmm_encore.dll.gz /resource:`"$payloadJsonc`",rtx_encore_default.jsonc /resource:`"$icon`",prism.ico"

$cmd = "& `"$netDir\csc.exe`" /platform:x64 /target:winexe /optimize+ /codepage:65001 `"/win32icon:$icon`" $resArgs `"/out:$tempOut`" $refArgs `"$src`""

Invoke-Expression $cmd

if ($LASTEXITCODE -eq 0 -and (Test-Path $tempOut)) {
    Write-Host "Successfully compiled single-file v6 exe: $tempOut"
    Write-Host "Output Size: $(((Get-Item $tempOut).Length / 1MB).ToString('0.00')) MB"
} else {
    Write-Error "Compilation failed with exit code $LASTEXITCODE"
    exit $LASTEXITCODE
}
