<#
.SYNOPSIS
    Compiles the HtmlUi HLSL includes with dxc so shader errors fail fast.
.DESCRIPTION
    Includes HtmlUiColor.hlsl and HtmlUiCore.hlsl in a throwaway wrapper that
    calls both conversion directions, then runs dxc on it. Because the wrapper
    is generated, a failure here points at the includes, not at Unity. Pass
    -Dxc to point at another dxc.exe (default: the Windows Kits redist path).
    The script exits non-zero when dxc is missing or compilation fails.
#>
[CmdletBinding()]
param([string]$Dxc = '')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$core = Join-Path $root 'Runtime\Unity\Resources\HtmlUi\HtmlUiCore.hlsl'
$color = Join-Path $root 'Runtime\Unity\Resources\HtmlUi\HtmlUiColor.hlsl'
foreach ($file in @($core, $color)) { if (-not (Test-Path $file)) { throw "Missing $file" } }
if ([string]::IsNullOrWhiteSpace($Dxc)) {
    $found = Get-Command dxc -ErrorAction SilentlyContinue
    if ($found) { $Dxc = $found.Source }
    else {
        $kits = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\Redist\D3D\x64\dxc.exe'
        if (Test-Path $kits) { $Dxc = $kits }
    }
}
if ([string]::IsNullOrWhiteSpace($Dxc) -or -not (Test-Path $Dxc)) { throw "dxc not found; pass -Dxc <path to dxc.exe>" }
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("htmlui-shader-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
try {
    $wrapper = Join-Path $tmp 'HtmlUiCheck.hlsl'
    $out = Join-Path $tmp 'HtmlUiCheck.dxil'
    @"
#include "$($color.Replace('\','/'))"
#include "$($core.Replace('\','/'))"
float4 main(float2 uv : TEXCOORD0) : SV_Target
{
    float3 lin = HtmlUiSrgbToLinear(float3(0.5, 0.5, 0.5));
    float3 back = HtmlUiLinearToSrgb(lin);
    float4 c = HtmlUiShade(float2(0.0,0.0), float2(10.0,10.0), float4(0.0,0.0,0.0,0.0), float4(0.0,0.0,0.0,0.0),
        float2(0.0,0.0), float2(1e6,1e6), 0.0, float2(0.5,0.5), float2(0.5,0.5), uv, 0.0, 0.0,
        float4(1.0,1.0,1.0,1.0), float4(0.0,0.0,0.0,0.0));
    return c + float4(back, 0.0);
}
"@ | Set-Content -Path $wrapper -Encoding ASCII
    & $Dxc -T ps_6_0 -E main $wrapper -Fo $out
    if ($LASTEXITCODE -ne 0) { throw "dxc failed with exit code $LASTEXITCODE" }
    Write-Host "HtmlUiCore.hlsl + HtmlUiColor.hlsl compile as ps_6_0"
} finally {
    Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue
}
