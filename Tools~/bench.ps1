<#
.SYNOPSIS
    Runs the HtmlUi performance benchmarks (BenchmarkDotNet, report-only).
.DESCRIPTION
    Builds Tools~\build\Benchmarks and runs it. Results land in
    BenchmarkDotNet.Artifacts next to the project. No baseline gating:
    compare numbers across runs/commits by eye (or diff the CSVs).
    -Filter passes a BenchmarkDotNet filter pattern, e.g. "*Layout*".
    -Job selects Dry (smoke), Short (quick) or Long (authoritative).
#>
param([string]$Filter, [string]$Job = "Dry")
$env:MSBUILDDISABLENODEREUSE = "1"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$args = @("run", "--project", (Join-Path $here "build/Benchmarks/HtmlUi.Benchmarks.csproj"), "-c", "Release", "--job", $Job)
$args += @("--filter", $(if ($Filter) { $Filter } else { "*" }))
& dotnet @args
exit $LASTEXITCODE
