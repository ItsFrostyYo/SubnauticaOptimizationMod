# Build the release DLL and generate its update manifest from compiled metadata.
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'SubnauticaOptimizationMod.csproj'
$loaderDirectory = dotnet msbuild $project -nologo -getProperty:LoaderDirectory
if ($LASTEXITCODE -ne 0) { throw 'Could not resolve the loader SDK.' }
$requiredSdk = [version]'1.0.6.0'
$sdk = Join-Path $loaderDirectory 'SNSRModLoader.dll'
$sdkFiles = @('Mono.Cecil.dll', '0Harmony.dll', 'SNSRModLoader.dll')
$missing = $sdkFiles | Where-Object { !(Test-Path -LiteralPath (Join-Path $loaderDirectory $_) -PathType Leaf) }
if ($missing -or [Reflection.AssemblyName]::GetAssemblyName($sdk).Version -ne $requiredSdk) {
    $package = Join-Path $PSScriptRoot '../SNSRModLoader/dist/SNSRModLoader-1.0.6-win-x64.zip'
    if (!(Test-Path -LiteralPath $package -PathType Leaf)) {
        throw 'SNSRModLoader 1.0.6 SDK not found. Set LoaderDirectory to its Mods/Loader folder or place its release ZIP in the neighboring SNSRModLoader/dist folder.'
    }
    $loaderDirectory = Join-Path $PSScriptRoot 'obj/loader-sdk/1.0.6'
    [void][IO.Directory]::CreateDirectory($loaderDirectory)
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($package)
    try {
        foreach ($name in $sdkFiles) {
            $entry = $archive.GetEntry("Mods/Loader/$name")
            if ($null -eq $entry) { throw "The loader release ZIP is missing $name." }
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $loaderDirectory $name), $true)
        }
    } finally {
        $archive.Dispose()
    }
    $sdk = Join-Path $loaderDirectory 'SNSRModLoader.dll'
}
$sdkVersion = [Reflection.AssemblyName]::GetAssemblyName($sdk).Version
if ($sdkVersion -ne $requiredSdk) {
    throw "Expected SNSRModLoader SDK $requiredSdk, found $sdkVersion in $sdk."
}
dotnet build $project -c Release --nologo "-p:LoaderDirectory=$loaderDirectory"
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$dll = Join-Path $PSScriptRoot 'dist/SubnauticaOptimizationMod.dll'
foreach ($assembly in $sdkFiles) {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $loaderDirectory $assembly))
}
$candidates = New-Object 'System.Collections.Generic.List[SNSRModLoader.PluginInfo]'
$warnings = New-Object 'System.Collections.Generic.List[string]'
[void][SNSRModLoader.Discovery]::Scan((Split-Path $dll), [SNSRModLoader.GameVersion]::September2018,
    [Action[string]]{ param($message) $warnings.Add($message) },
    [Action[SNSRModLoader.PluginInfo]]{ param($plugin) if ($plugin.Path -eq $dll) { $candidates.Add($plugin) } })
if ($candidates.Count -ne 1) { throw "Cannot read built plugin metadata: $($warnings -join '; ')" }
$info = $candidates[0]
$builtAssembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($dll)
try {
    $loaderReference = $builtAssembly.MainModule.AssemblyReferences | Where-Object Name -eq 'SNSRModLoader'
    $minimumLoader = $loaderReference.Version.ToString(3)
} finally {
    $builtAssembly.Dispose()
}

[xml]$manifest = '<modUpdate schemaVersion="1" />'
$manifest.modUpdate.SetAttribute('id', $info.Id)
$manifest.modUpdate.SetAttribute('version', $info.Version)
$manifest.modUpdate.SetAttribute('minimumLoaderVersion', $minimumLoader)
$manifest.modUpdate.SetAttribute('sha256', $info.Sha256)
$manifest.modUpdate.SetAttribute('url', "https://github.com/$($info.UpdateRepository)/releases/download/v$($info.Version)/SubnauticaOptimizationMod.dll")
foreach ($game in $info.Targets) {
    $target = $manifest.CreateElement('target')
    $target.SetAttribute('version', $game.ToString())
    [void]$manifest.modUpdate.AppendChild($target)
}
$manifest.Save((Join-Path $PSScriptRoot 'dist/mod-update.xml'))
Write-Host "Built dist/SubnauticaOptimizationMod.dll and updated dist/mod-update.xml (v$($info.Version); $($info.Targets -join ', '))."
