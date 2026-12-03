<#
.SYNOPSIS
    Audit statico della UI: violazioni dei design token e rischi High-DPI.

.DESCRIPTION
    Scansiona i .cs di EQControl (esclusi Designer e UIStyle.cs) cercando:
      - Color.FromArgb / Color.FromName fuori da UIStyle (colori hardcoded)
      - new Font(...) fuori da UIStyle (font hardcoded)
      - coordinate assolute (.Location = new Point) fuori dai Designer
      - controlli custom senza AccessibleName
    Esce 3 se trova violazioni (informativo), 0 se pulito, 1 su errore.

.EXAMPLE
    .\tools\ui-audit.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$Root
)

$ErrorActionPreference = 'Stop'
if (-not $Root) {
    $Root = if ($PSScriptRoot) { Split-Path -Parent $PSScriptRoot } else { (Get-Location).Path }
}

try {
    $uiDir = Join-Path $Root 'EQControl'
    if (-not (Test-Path -LiteralPath $uiDir)) { Write-Error "Cartella EQControl non trovata."; exit 1 }

    $files = @(Get-ChildItem -LiteralPath $uiDir -Filter *.cs -File -Recurse |
        Where-Object { $_.Name -notmatch '\.Designer\.cs$' -and $_.Name -ne 'UIStyle.cs' })

    $findings = New-Object System.Collections.Generic.List[object]
    foreach ($f in $files) {
        $lineNo = 0
        foreach ($line in (Get-Content -LiteralPath $f.FullName)) {
            $lineNo++
            if ($line -match 'Color\.FromArgb|Color\.FromName') {
                $findings.Add([pscustomobject]@{ File = $f.Name; Line = $lineNo; Rule = 'COLORE-HARDCODED'; Detail = $line.Trim() })
            }
            if ($line -match 'new\s+(System\.Drawing\.)?Font\(') {
                $findings.Add([pscustomobject]@{ File = $f.Name; Line = $lineNo; Rule = 'FONT-HARDCODED'; Detail = $line.Trim() })
            }
            if ($line -match '\.Location\s*=\s*new\s+(System\.Drawing\.)?Point') {
                $findings.Add([pscustomobject]@{ File = $f.Name; Line = $lineNo; Rule = 'LAYOUT-ASSOLUTO'; Detail = $line.Trim() })
            }
        }
    }

    foreach ($custom in @('GEQ.cs', 'EQBar.cs', 'MessageBoxForm.cs')) {
        $p = Join-Path $uiDir $custom
        if (Test-Path -LiteralPath $p) {
            $txt = Get-Content -LiteralPath $p -Raw
            if ($txt -notmatch 'AccessibleName') {
                $findings.Add([pscustomobject]@{ File = $custom; Line = 0; Rule = 'A11Y-NO-ACCESSIBLENAME'; Detail = 'controllo custom senza AccessibleName' })
            }
        }
    }

    Write-Host ""
    Write-Host "UI audit - $(@($files).Count) file analizzati" -ForegroundColor Cyan
    if ($findings.Count -eq 0) { Write-Host "Nessuna violazione rilevata." -ForegroundColor Green; exit 0 }

    $findings | Group-Object Rule | ForEach-Object {
        Write-Host ""
        Write-Host ("[{0}] {1} occorrenze" -f $_.Name, $_.Count) -ForegroundColor Yellow
        $_.Group | Select-Object -First 15 | ForEach-Object {
            Write-Host ("  {0}:{1}  {2}" -f $_.File, $_.Line, $_.Detail)
        }
        if ($_.Count -gt 15) { Write-Host ("  ... e altri {0}" -f ($_.Count - 15)) }
    }
    Write-Host ""
    Write-Host "Nota: LAYOUT-ASSOLUTO e COLORE-HARDCODED sono debiti noti (vedi docs\PROJECT_AUDIT.md e docs\DESIGN_SYSTEM.md)." -ForegroundColor DarkGray
    exit 3
}
catch {
    Write-Error "ui-audit: $($_.Exception.Message)"
    exit 1
}
