<#
.SYNOPSIS
  Mutation check for the characterization tests: applies one small change at a time to src/Legacy/RentalPricer.cs,
  runs dotnet test, and reports whether the tests caught it ("killed") or not ("SURVIVED"). Restores the file
  afterwards. Use only on the tagged `characterized` code; later tags no longer contain these exact lines.
  Tested in Windows PowerShell 5.1; written to run in PowerShell 7 too (untested).
#>param([string]$Repo = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = "Continue"
Set-Location $Repo
$f = "src\Legacy\RentalPricer.cs"
$orig = Get-Content $f -Raw
$mutants = @(
    @("weekend 0.25 -> 0.3", "rate * 0.25 * weekendDays", "rate * 0.3 * weekendDays"),
    @("week deal 2 free days -> 1", "chargedDays = days - weeks * 2;", "chargedDays = days - weeks * 1;"),
    @("weekend cap removed", "if (weekendDays > chargedDays) weekendDays = chargedDays;", ""),
    @("too long 60 -> 59", "if (days > 60)", "if (days > 59)"),
    @("loyalty > 5 -> >= 5", "memberSince.Year > 5", "memberSince.Year >= 5"),
    @("FLAT5 >= 25 -> > 25", "if (sub >= 25)", "if (sub > 25)"),
    @("NEWBIE 30 -> 31 days", "TotalDays <= 30", "TotalDays <= 31"),
    @("late cap 60 -> 70", "late > 60)", "late > 70)"),
    @("pro deposit not halved", "deposit = deposit / 2;", ""),
    @("points cap half -> full", "double maxOff = total / 2;", "double maxOff = total;"),
    @("pro earns x3", "(t == ""pro"" ? 2 : 1)", "(t == ""pro"" ? 3 : 1)"),
    @("bundle 5 -> 4", "rental -= 5;", "rental -= 4;"),
    @("away-from-zero rounding on items", "itemTotal = Math.Round(itemTotal, 2);", "itemTotal = Math.Round(itemTotal, 2, MidpointRounding.AwayFromZero);"),
    @("SPRING10 months 3-5 -> 3-6", "start.Month <= 5", "start.Month <= 6"),
    @("expired check uses start date", "if (memberExpires < DateTime.Now)", "if (memberExpires < start)")
)
foreach ($m in $mutants) {
    if (-not $orig.Contains($m[1])) { "{0,-38} NOT APPLIED (text not found)" -f $m[0]; continue }
    Set-Content $f ($orig.Replace($m[1], $m[2])) -NoNewline
    $o = dotnet test 2>&1 | Select-String "Passed!|Failed!|error CS" | Select-Object -First 1
    $line = "$o".Trim()
    $verdict = if ($line -match "Failed:\s+(\d+)" -and [int]$Matches[1] -gt 0) { "killed ($($Matches[1]) failing)" } elseif ($line -match "error CS") { "compile error" } else { "SURVIVED" }
    "{0,-38} {1}" -f $m[0], $verdict
}
Set-Content $f $orig -NoNewline
Get-ChildItem tests\Legacy.Tests\approved -Filter *.received.txt | Remove-Item
"restored: $(if ((git status --porcelain src) -eq $null) { 'yes' } else { 'NO' })"

