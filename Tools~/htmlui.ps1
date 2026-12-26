<#
.SYNOPSIS
    Command-line entry point: check, render, texts and reference.
.DESCRIPTION
    Forwards every argument to HtmlUi.Cli (Tools~\build\Cli). See section 12 of
    Documentation~\guide.md for the commands and flags. There is deliberately
    no param block: PowerShell would otherwise bind -o (the output option) to
    one of its own parameters instead of passing it through.
#>
# No param block: PowerShell would take -o for one of its own parameters.
$env:MSBUILDDISABLENODEREUSE = "1"
$project = Join-Path $PSScriptRoot "build\Cli\HtmlUi.Cli.csproj"
& dotnet run --project $project -c Release -- @args
exit $LASTEXITCODE
