# Compares the responses saved from the legacy and the migrated copy of an eShop app (save-responses.ps1).
# Prints a line per response; fails only if a response named in -MustMatch differs, byte for byte.
#   ./compare.ps1 -Legacy C:\temp\legacy -Migrated C:\temp\migrated -MustMatch api_files
param(
    [Parameter(Mandatory)][string]$Legacy,
    [Parameter(Mandatory)][string]$Migrated,
    [string[]]$MustMatch = @()
)
$ErrorActionPreference = "Stop"
$failed = @()
foreach ($file in Get-ChildItem $Legacy -Filter *.body | Sort-Object Name) {
    $name = $file.BaseName
    $other = Join-Path $Migrated $file.Name
    if (-not (Test-Path $other)) { Write-Host "MISSING  $name (not saved from the migrated app)"; $failed += $name; continue }
    $a = [IO.File]::ReadAllBytes($file.FullName)
    $b = [IO.File]::ReadAllBytes($other)
    $typeA = Get-Content (Join-Path $Legacy "$name.type") -Raw
    $typeB = Get-Content (Join-Path $Migrated "$name.type") -Raw
    $same = [Linq.Enumerable]::SequenceEqual($a, $b)
    $verdict = if ($same) { "SAME" } else { "DIFFERS" }
    Write-Host ("{0,-8} {1,-22} legacy {2,7} bytes [{3}]  migrated {4,7} bytes [{5}]" -f $verdict, $name, $a.Length, $typeA.Trim(), $b.Length, $typeB.Trim())
    if (-not $same) {
        $first = 0
        while ($first -lt [Math]::Min($a.Length, $b.Length) -and $a[$first] -eq $b[$first]) { $first++ }
        Write-Host "         first difference at byte $first"
        if ($MustMatch -contains $name) {
            $failed += $name
            foreach ($pair in @(@("legacy", $a), @("migrated", $b))) {
                $start = [Math]::Max(0, $first - 32)
                $slice = $pair[1][$start..([Math]::Min($pair[1].Length, $first + 96) - 1)]
                Write-Host "         $($pair[0]) from byte ${start}: $([BitConverter]::ToString($slice))"
            }
        }
    }
}
if ($failed) { throw "Must match but differ: $($failed -join ', ')" }
Write-Host "Compared $((Get-ChildItem $Legacy -Filter *.body).Count) responses."
