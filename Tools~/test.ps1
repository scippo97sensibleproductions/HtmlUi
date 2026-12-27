<#
.SYNOPSIS
    Runs the NUnit test suite outside Unity (needs the .NET 10 SDK).
.DESCRIPTION
    Wraps `dotnet run` on Tools~\build\Tests\HtmlUi.Tests.csproj in Release.
    -Layer narrows the run to one test folder (Dom, Css, Text, Layout, Paint,
    Raster, Engine, Unity, ...). -Filter passes a substring the test runner
    matches against test names. The exit code is the test result: 0 when all
    tests pass, non-zero otherwise, so CI can call this script directly.
#>
param([string]$Layer, [string]$Filter)
$env:MSBUILDDISABLENODEREUSE = "1"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
# The test assembly compiles Cli sources directly, which can mask a broken Cli project; build it explicitly.
& dotnet build (Join-Path $here "build/Cli/HtmlUi.Cli.csproj") -c Release --nologo -v q
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$args = @("run", "--project", (Join-Path $here "build/Tests/HtmlUi.Tests.csproj"), "-c", "Release")
if ($Layer) { $args += @("--layer", $Layer) }
if ($Filter) { $args += @("--filter", $Filter) }
& dotnet @args
exit $LASTEXITCODE
