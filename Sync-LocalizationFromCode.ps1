<#
.SYNOPSIS
    Extracts all unique localization strings ({=id}text) from .cs files, validates them
    against the English strings XML, and updates the XML with any missing or changed entries.

.PARAMETER english_file
    Path to the English strings XML (e.g. _Module\ModuleData\Languages\std_module_strings_xml.xml).
    Default: _Module\ModuleData\Languages\std_module_strings_xml.xml under project root.

.PARAMETER project_root
    Root folder to search for .cs files. Default: script directory.

.NOTES
    Only IDs that match the module convention are added or updated: exactly 12 characters,
    consisting of digits (0-9), uppercase (A-Z), and lowercase (a-z). Other IDs in code
    (e.g. from Native) are ignored.

.EXAMPLE
    .\Sync-LocalizationFromCode.ps1
    .\Sync-LocalizationFromCode.ps1 -english_file "_Module\ModuleData\Languages\std_module_strings_xml.xml"
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $false)]
    [string]$english_file = "",

    [Parameter(Mandatory = $false)]
    [string]$project_root = ""
)

$ErrorActionPreference = "Stop"

# Resolve paths: script is in project root
$rootDir = if ($project_root) { $project_root } else { if ($PSScriptRoot) { $PSScriptRoot } else { (Get-Location).Path } }
$projectRoot = [System.IO.Path]::GetFullPath($rootDir)

if (-not $english_file) {
    $englishPath = [System.IO.Path]::GetFullPath((Join-Path $projectRoot "_Module\ModuleData\Languages\std_module_strings_xml.xml"))
} else {
    $englishPath = [System.IO.Path]::GetFullPath((Join-Path $projectRoot $english_file))
}
if (-not (Test-Path -LiteralPath $englishPath -PathType Leaf)) {
    Write-Error "English file not found: $englishPath"
    exit 1
}

function Unescape-CSharpString {
    param([string]$raw)
    if (-not $raw) { return "" }
    $t = $raw -replace '\\n', "`n" -replace '\\r', "`r" -replace '\\t', "`t"
    $t = $t -replace '\\"', '"' -replace '\\\\', [char]0xFFFF
    $t = $t -replace [char]0xFFFF, '\'
    return $t
}

function Escape-XmlAttributeValue {
    param([string]$value)
    if (-not $value) { return "" }
    $value -replace '&', '&amp;' -replace '"', '&quot;' -replace '<', '&lt;' -replace '>', '&gt;' -replace "`r`n", '&#10;' -replace "`n", '&#10;' -replace "`r", '&#10;'
}

# Normalize text for comparison: XML stores newlines as &#10;
function Normalize-TextForCompare {
    param([string]$text)
    if (-not $text) { return "" }
    $t = $text -replace "`r`n", "`n" -replace "`r", "`n"
    $t = $t -replace '&#10;', "`n"
    return $t.TrimEnd()
}

# Regex: " then {= then id (alphanumeric) then } then text (no unescaped ") then "
# Text part: any char except " or \ OR backslash+any char (so \" and \\ are ok)
$pattern = '"\{=([A-Za-z0-9]+)\}((?:[^"\\]|\\.)*)"'
$regex = [System.Text.RegularExpressions.Regex]::new($pattern)

# Gather all .cs files (exclude bin, obj)
$csFiles = Get-ChildItem -Path $projectRoot -Filter "*.cs" -Recurse -File |
    Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }

$codeStrings = @{}   # id -> text (first occurrence; normalized for comparison)
$codeOrder = @()     # order of first occurrence for new ids

foreach ($file in $csFiles) {
    $content = [System.IO.File]::ReadAllText($file.FullName, [System.Text.Encoding]::UTF8)
    $matches = $regex.Matches($content)
    foreach ($m in $matches) {
        $id = $m.Groups[1].Value
        $rawText = $m.Groups[2].Value
        $text = Unescape-CSharpString $rawText
        if (-not $codeStrings.ContainsKey($id)) {
            $codeStrings[$id] = $text
            $codeOrder += $id
        }
        else {
            $existing = $codeStrings[$id]
            $normExisting = Normalize-TextForCompare $existing
            $normNew = Normalize-TextForCompare $text
            if ($normExisting -ne $normNew) {
                Write-Warning "Duplicate ID '$id' with different text in $($file.Name). Using first occurrence."
            }
        }
    }
}

Write-Host "Extracted $($codeStrings.Count) unique string(s) from $($csFiles.Count) .cs file(s)."

# Load English XML
$engXml = [xml]::new()
$engXml.PreserveWhitespace = $true
$engXml.Load($englishPath)

$existingIds = @{}
$existingOrder = @()
foreach ($node in $engXml.SelectNodes("//base/strings/string")) {
    $existingIds[$node.id] = $node.text
    $existingOrder += $node.id
}

# Valid module string ID: exactly 12 characters, 0-9 A-Z a-z only
$validIdPattern = '^[0-9A-Za-z]{12}$'

# Determine: missing ids, ids to update (text differs); only consider IDs matching module convention
$toAdd = @()
$toUpdate = @()
$skippedIds = @()
foreach ($id in $codeOrder) {
    if ($id -notmatch $validIdPattern) {
        $skippedIds += $id
        continue
    }
    $codeText = $codeStrings[$id]
    $normCode = Normalize-TextForCompare $codeText
    if (-not $existingIds.ContainsKey($id)) {
        $toAdd += @{ Id = $id; Text = $codeText }
    }
    else {
        $xmlText = $existingIds[$id]
        $normXml = Normalize-TextForCompare $xmlText
        if ($normCode -ne $normXml) {
            $toUpdate += @{ Id = $id; Text = $codeText }
        }
    }
}
if ($skippedIds.Count -gt 0) {
    Write-Host "Skipped $($skippedIds.Count) string(s) with ID not matching 12 alphanumeric chars: $($skippedIds -join ', ')"
}

if ($toAdd.Count -eq 0 -and $toUpdate.Count -eq 0) {
    Write-Host "English file is up to date. No changes."
    exit 0
}

if ($toUpdate.Count -gt 0) {
    Write-Host "Updating $($toUpdate.Count) string(s) (text differs from code):"
    foreach ($entry in $toUpdate) { Write-Host "  - $($entry.Id)" }
}
if ($toAdd.Count -gt 0) {
    Write-Host "Adding $($toAdd.Count) new string(s):"
    foreach ($entry in $toAdd) { Write-Host "  - $($entry.Id)" }
}

# Apply updates: update existing text, add new nodes
foreach ($entry in $toUpdate) {
    $existingIds[$entry.Id] = $entry.Text
}
foreach ($entry in $toAdd) {
    $existingIds[$entry.Id] = $entry.Text
    $existingOrder += $entry.Id
}

# Preserve formatting: write via line-by-line so we keep indentation like Update-Translation.ps1
$encoding = New-Object System.Text.UTF8Encoding $false
$lines = [System.IO.File]::ReadAllLines($englishPath, $encoding)
$idxStrings = -1
$idxEndStrings = -1
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match '^\s*<strings>\s*$') { $idxStrings = $i }
    if ($lines[$i] -match '^\s*</strings>\s*$') { $idxEndStrings = $i; break }
}
if ($idxStrings -ge 0 -and $idxEndStrings -ge 0) {
    $stringIndent = "  "
    for ($i = $idxStrings + 1; $i -lt $idxEndStrings; $i++) {
        if ($lines[$i] -match '^\s*<string\s+id=') {
            if ($lines[$i] -match '^(\s+)<string') { $stringIndent = $Matches[1] }
            break
        }
    }
    $outLines = New-Object System.Collections.ArrayList
    for ($i = 0; $i -le $idxStrings; $i++) { [void]$outLines.Add($lines[$i]) }
    foreach ($id in $existingOrder) {
        $text = $existingIds[$id]
        $escaped = Escape-XmlAttributeValue $text
        [void]$outLines.Add("${stringIndent}<string id=`"$id`" text=`"$escaped`" />")
    }
    for ($i = $idxEndStrings; $i -lt $lines.Count; $i++) { [void]$outLines.Add($lines[$i]) }
    [System.IO.File]::WriteAllLines($englishPath, $outLines, $encoding)
}
else {
    $engXml.Save($englishPath)
}

Write-Host "Updated: $englishPath"
