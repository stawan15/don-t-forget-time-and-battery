$ErrorActionPreference = 'Stop'

$manifest = Get-Content DontForgetTimeAndBattery/manifest.json -Raw | ConvertFrom-Json
foreach ($key in @('Name', 'Author', 'Version', 'UniqueID', 'EntryDll')) {
    if (-not $manifest.$key) { throw "manifest.json is missing $key" }
}

$csproj = [xml](Get-Content DontForgetTimeAndBattery/DontForgetTimeAndBattery.csproj -Raw)
$version = @($csproj.Project.PropertyGroup.Version) | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw "csproj is missing <Version>" }
if ($manifest.Version -ne $version) {
    throw "manifest Version $($manifest.Version) does not match csproj Version $version"
}

Write-Host "manifest OK: $($manifest.Name) $($manifest.Version) [$($manifest.UniqueID)]"
