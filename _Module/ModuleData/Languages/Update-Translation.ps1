<#
.SYNOPSIS
    Syncs a translated localization file with the English source: adds new strings
    (with English text as placeholder) and removes strings that no longer exist in English.

.PARAMETER english_file
    Path to the English strings XML (e.g. std_module_strings_xml.xml).

.PARAMETER translated_file
    Path to the translated strings XML (e.g. DE\std_module_strings_xml_ger-DE.xml).
    Updated in place: new <string> elements get English text; obsolete entries are removed;
    all <string> entries are output in the same order as in the English file.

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
    $value -replace '&', '&amp;' -replace '"', '&quot;' -replace '<', '&lt;' -replace '>', '&gt;' -replace "`r`n", '&#10;' -replace "`n", '&#10;' -replace "`r", '&#10;'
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

# Translated id -> text (only for ids that still exist in English; we keep their translation)
$transMap = @{}
foreach ($node in $transXml.SelectNodes("//base/strings/string")) {
    if ($engIdSet.Contains($node.id)) { $transMap[$node.id] = $node.text }
}

$hasChanges = ($newIds.Count -gt 0) -or ($obsoleteIds.Count -gt 0)
if ($obsoleteIds.Count -gt 0) {
    Write-Host "Removing $($obsoleteIds.Count) obsolete string(s) (no longer in English file):"
    foreach ($id in $obsoleteIds) { Write-Host "  - $id" }
}
if ($newIds.Count -gt 0) {
    Write-Host "Adding $($newIds.Count) new string(s) (with English text as placeholder for you to translate):"
    foreach ($id in $newIds) { Write-Host "  - $id" }
}
if (-not $hasChanges) {
    Write-Host "Reordering translated strings to match English file order."
}

# Read translated file to get header (before <strings>), footer (after </strings>), and indent
$encoding = New-Object System.Text.UTF8Encoding $false
$transLines = [System.IO.File]::ReadAllLines($translatedPath, $encoding)
$idxStrings = -1
$idxEndStrings = -1
for ($i = 0; $i -lt $transLines.Count; $i++) {
    if ($transLines[$i] -match '^\s*<strings>\s*$') { $idxStrings = $i }
    if ($transLines[$i] -match '^\s*</strings>\s*$') { $idxEndStrings = $i; break }
}
if ($idxStrings -lt 0 -or $idxEndStrings -lt 0) {
    Write-Error "Could not find <strings> or </strings> in translated file."
    exit 1
}

# Detect indentation from first <string> line between <strings> and </strings>
$stringIndent = "  "
for ($i = $idxStrings + 1; $i -lt $idxEndStrings; $i++) {
    if ($transLines[$i] -match '^\s*<string\s+id=') {
        if ($transLines[$i] -match '^(\s+)<string') { $stringIndent = $Matches[1] }
        break
    }
}

# Build output: header + string lines in English order + footer
$outLines = New-Object System.Collections.ArrayList
for ($i = 0; $i -le $idxStrings; $i++) { [void]$outLines.Add($transLines[$i]) }
foreach ($id in $engIds) {
    $text = if ($transMap.ContainsKey($id)) { $transMap[$id] } else { $engMap[$id] }
    $escaped = Escape-XmlAttributeValue $text
    [void]$outLines.Add("${stringIndent}<string id=`"$id`" text=`"$escaped`" />")
}
for ($i = $idxEndStrings; $i -lt $transLines.Count; $i++) { [void]$outLines.Add($transLines[$i]) }

[System.IO.File]::WriteAllLines($translatedPath, $outLines, $encoding)
Write-Host "Updated: $translatedPath"
