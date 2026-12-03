# DotNetForge — run a level example (PowerShell)
# Usage:
#   .\scripts\run-examples.ps1 -Help
#   .\scripts\run-examples.ps1 -List
#   .\scripts\run-examples.ps1 -Level 3 -Example 04-good-queries-n-plus-1
#   .\scripts\run-examples.ps1 -Level 1 -Example 01-types-and-nullable
#
# NOTE: the examples are short code snippets, not runnable projects.
# A single .cs file runs with dotnet-script (install once:
# dotnet tool install -g dotnet-script). A snippet that has no '#r nuget'
# line needs no packages. A folder example runs with plain 'dotnet run'.
# Level 2 examples are the exception: they are Program.cs excerpts that
# only build inside a project created with `dotnet new web`, so this
# script refuses them — create the project and replace Program.cs instead.
#
# The script finds the example under the level's examples/ directory:
# a folder example runs with `dotnet run`, a single .cs file runs with
# dotnet-script, and a Level 2 example is refused (see the NOTE above).

param(
    [int]$Level = 0,
    [string]$Example = "",
    [switch]$List,
    [switch]$Help
)

$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)

function Show-Help {
    @"
DotNetForge example runner

Usage:
  .\scripts\run-examples.ps1 -Level <1-6> -Example <name>   Run one example
  .\scripts\run-examples.ps1 -List                          List all examples
  .\scripts\run-examples.ps1 -Help                          Show this help

Parameters:
  -Level <n>     Level number, 1 to 6 (6 is the Beyond the Roadmap appendix)
  -Example <n>   Example name (without .cs), e.g. 04-good-queries-n-plus-1
  -List          List every example in every level
  -Help          Show this help

Examples:
  .\scripts\run-examples.ps1 -Level 3 -Example 04-good-queries-n-plus-1
  .\scripts\run-examples.ps1 -Level 1 -Example 01-types-and-nullable
  .\scripts\run-examples.ps1 -List
"@
}

function List-Examples {
    Write-Host "DotNetForge examples:"
    Write-Host ""
    $levelDirs = Get-ChildItem -Path $Root -Directory -Filter "0*-*" | Sort-Object Name
    foreach ($dir in $levelDirs) {
        Write-Host "== $($dir.Name) =="
        $examplesDir = Join-Path $dir.FullName "examples"
        if (Test-Path $examplesDir) {
            $files = @(Get-ChildItem -Path $examplesDir | Sort-Object Name)
            if ($files.Count -eq 0) {
                Write-Host "   (no examples yet)"
            } else {
                foreach ($f in $files) {
                    Write-Host "   - $($f.Name)"
                }
            }
        } else {
            Write-Host "   (no examples folder yet)"
        }
        Write-Host ""
    }
}

if ($Help) {
    Show-Help
    exit 0
}

if ($List) {
    List-Examples
    exit 0
}

if ($Level -eq 0 -or [string]::IsNullOrWhiteSpace($Example)) {
    Write-Error "You must give -Level and -Example. Try: .\scripts\run-examples.ps1 -List"
    exit 1
}

if ($Level -lt 1 -or $Level -gt 6) {
    Write-Error "-Level must be 1, 2, 3, 4, 5 or 6."
    exit 1
}

$levelDir = Get-ChildItem -Path $Root -Directory -Filter "0$Level-*" | Select-Object -First 1
if ($null -eq $levelDir) {
    Write-Error "Level $Level folder not found under $Root."
    exit 1
}

# Level 2 examples are Program.cs excerpts, not standalone files: they only
# build inside a project created with `dotnet new web`, so neither
# `dotnet run` nor dotnet-script can run them from the examples folder.
if ($Level -eq 2) {
    Write-Error "Level 2 examples are Program.cs excerpts, not standalone files."
    Write-Error "Run one like this instead:"
    Write-Error "  dotnet new web -n MyExample"
    Write-Error "  cd MyExample"
    Write-Error "  # replace Program.cs with $($levelDir.FullName)\examples\$($Example).cs, then:"
    Write-Error "  dotnet run"
    exit 1
}

$targetFile = Join-Path $levelDir.FullName "examples\$($Example).cs"
$targetDir = Join-Path $levelDir.FullName "examples\$Example"

if (Test-Path $targetDir -PathType Container) {
    Write-Host "Running example '$Example' from level $Level ..."
    Write-Host "Folder: $targetDir"
    try {
        Push-Location $targetDir -ErrorAction Stop
    } catch {
        Write-Error "Could not enter folder $targetDir."
        exit 1
    }
    try {
        dotnet run
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    } finally {
        Pop-Location
    }
} elseif (Test-Path $targetFile -PathType Leaf) {
    Write-Host "Running example '$Example' from level $Level ..."
    Write-Host "File: $targetFile"
    # Single-file examples run with dotnet-script if installed.
    $scriptTool = Get-Command dotnet-script -ErrorAction SilentlyContinue
    if ($null -ne $scriptTool) {
        dotnet-script $targetFile
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    } else {
        [Console]::Error.WriteLine("")
        [Console]::Error.WriteLine("This example is a single .cs file.")
        [Console]::Error.WriteLine("To run it, install dotnet-script once:")
        [Console]::Error.WriteLine("  dotnet tool install -g dotnet-script")
        [Console]::Error.WriteLine("Then run:")
        [Console]::Error.WriteLine("  dotnet-script `"$targetFile`"")
        exit 1
    }
} else {
    Write-Error "Example '$Example' not found in $($levelDir.FullName)\examples\. Try: .\scripts\run-examples.ps1 -List"
    exit 1
}
