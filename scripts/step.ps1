<#
.SYNOPSIS
  One refactoring step: run dotnet test and, only if it is green, commit everything with the given message.
  Prints the test summary either way. Tested in Windows PowerShell 5.1; written to run in PowerShell 7 too (untested).
#>
param([Parameter(Mandatory)][string]$Message)
$ErrorActionPreference = "Continue"
Set-Location (Split-Path $PSScriptRoot -Parent)
$output = dotnet test 2>&1
$summary = $output | Select-String "Passed!|Failed!|error CS" | Select-Object -First 3 | ForEach-Object { $_.Line.Trim() }
$summary
if ($LASTEXITCODE -ne 0) { "NOT committed: tests are not green"; exit 1 }
git add -A 2>&1 | Out-Null
git commit -q -m $Message 2>&1 | Out-Null
git log --oneline -1
