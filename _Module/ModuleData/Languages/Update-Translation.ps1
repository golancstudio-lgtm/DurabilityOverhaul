<#
.SYNOPSIS
    Syncs a translated localization file with the English source: adds new strings
    (with English text as placeholder) and removes strings that no longer exist in English.

.PARAMETER english_file
    Path to the English strings XML (e.g. std_module_strings_xml.xml).

.PARAMETER translated_file
    Path to the translated strings XML (e.g. DE\std_module_strings_xml_ger-DE.xml).
    Updated in place: new <string> elements get English text; obsolete entries are removed.

.EXAMPLE
    .\Update-Translation.ps1 -english_file "std_module_strings_xml.xml" -translated_file "DE\std_module_strings_xml_ger-DE.xml"
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0, HelpMessage = "Path to the English strings XML file")]
    [string]$english_file,

    [Parameter(Mandatory = $true, Position = 1, HelpMessage = "Path to the translated strings XML file to update")]
    [string]$translated_file
)

function Escape-XmlAttributeValue {
    param([string]$value)
    if (-not $value) { return "" }
    $value -replace '&', '&amp;' -replace '"', '&quot;' -replace '<', '&lt;' -replace '>', '&gt;'
}

# Resolve paths
$englishPath = $PSCmdlet.GetUnresolvedProviderPathFromPSPath($english_file)
$translatedPath = $PSCmdlet.GetUnresolvedProviderPathFromPSPath($translated_file)

if (-not (Test-Path -LiteralPath $englishPath -PathType Leaf)) {
    Write-Error "English file not found: $englishPath"
    exit 1
}
if (-not (Test-Path -LiteralPath $translatedPath -PathType Leaf)) {
    Write-Error "Translated file not found: $translatedPath"
    exit 1
}

# Parse English file: get id -> text and preserve order of ids
$engXml = [xml]::new()
$engXml.PreserveWhitespace = $true
$engXml.Load($englishPath)
$engIds = @()
$engMap = @{}
foreach ($node in $engXml.SelectNodes("//base/strings/string")) {
    $engMap[$node.id] = $node.text
    $engIds += $node.id
}

# Parse translated file: get existing ids
$transXml = [xml]::new()
$transXml.PreserveWhitespace = $true
$transXml.Load($translatedPath)
$transIds = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($node in $transXml.SelectNodes("//base/strings/string")) {
    [void]$transIds.Add($node.id)
}

# English id set for removal check
$engIdSet = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($id in $engIds) { [void]$engIdSet.Add($id) }

# New ids in English order (so added entries follow the same order as in English)
$newIds = @($engIds | Where-Object { -not $transIds.Contains($_) })

# Obsolete ids: in translated file but no longer in English
$obsoleteIds = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($node in $transXml.SelectNodes("//base/strings/string")) {
    if (-not $engIdSet.Contains($node.id)) { [void]$obsoleteIds.Add($node.id) }
}

if ($newIds.Count -eq 0 -and $obsoleteIds.Count -eq 0) {
    Write-Host "No changes needed. Translated file is already in sync with English."
    exit 0
}

if ($obsoleteIds.Count -gt 0) {
    Write-Host "Removing $($obsoleteIds.Count) obsolete string(s) (no longer in English file):"
    foreach ($id in $obsoleteIds) { Write-Host "  - $id" }
}
if ($newIds.Count -gt 0) {
    Write-Host "Adding $($newIds.Count) new string(s) (with English text as placeholder for you to translate):"
    foreach ($id in $newIds) { Write-Host "  - $id" }
}

# Read translated file as raw lines to preserve formatting and insert new lines before </strings>
$encoding = New-Object System.Text.UTF8Encoding $false
$transLines = [System.IO.File]::ReadAllLines($translatedPath, $encoding)
$newLines = New-Object System.Collections.ArrayList

# Detect indentation used for <string> lines (e.g. "  " or "    ")
$stringIndent = "  "
for ($i = 0; $i -lt $transLines.Count; $i++) {
    $line = $transLines[$i]
    if ($line -match '^\s*<string\s+id=') {
        if ($line -match '^(\s+)<string') {
            $stringIndent = $Matches[1]
        }
        break
    }
}

$inserted = $false
foreach ($line in $transLines) {
    # Skip obsolete <string> lines (id present in translated but not in English)
    if ($line -match '^\s*<string\s+id="([^"]+)"') {
        if ($obsoleteIds.Contains($Matches[1])) { continue }
    }
    if (-not $inserted -and $line -match '^\s*</strings>\s*$') {
        # Insert new string lines before </strings>
        foreach ($id in $newIds) {
            $text = $engMap[$id]
            $escaped = Escape-XmlAttributeValue $text
            [void]$newLines.Add("${stringIndent}<string id=`"$id`" text=`"$escaped`" />")
        }
        $inserted = $true
    }
    [void]$newLines.Add($line)
}

[System.IO.File]::WriteAllLines($translatedPath, $newLines, $encoding)
Write-Host "Updated: $translatedPath"
