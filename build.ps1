param(
    [switch]$Install,
    [string]$KeePassPath = "C:\Program Files\KeePass Password Safe 2\KeePass.exe",
    [string]$CompilerPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    [string]$InstallDir = "C:\Program Files\KeePass Password Safe 2\Plugins"
)

$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$BinDir = Join-Path $Root "bin\Release"
$PluginDll = Join-Path $BinDir "KeePassGpgAgentPreset.dll"
$PluginXml = Join-Path $BinDir "KeePassGpgAgentPreset.xml"
$TestExe = Join-Path $BinDir "KeePassGpgAgentPreset.Tests.exe"

if (-not (Test-Path -LiteralPath $KeePassPath)) {
    throw "KeePass.exe was not found at $KeePassPath"
}

if (-not (Test-Path -LiteralPath $CompilerPath)) {
    throw "The .NET Framework C# compiler was not found at $CompilerPath"
}

New-Item -ItemType Directory -Path $BinDir -Force | Out-Null

$PluginSources = @(
    "src\AssemblyInfo.cs",
    "src\PresetEntry.cs",
    "src\PresetProcessResult.cs",
    "src\PresetResult.cs",
    "src\GpgAgentPresetter.cs",
    "src\GpgPresetProcess.cs",
    "src\KeePassEntryReader.cs",
    "src\KeePassGpgAgentPresetExt.cs"
) | ForEach-Object { Join-Path $Root $_ }

$PluginArgs = @(
    "/nologo",
    "/target:library",
    "/optimize+",
    "/warn:4",
    "/warnaserror+",
    "/doc:$PluginXml",
    "/out:$PluginDll",
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll",
    "/reference:$KeePassPath"
) + $PluginSources

& $CompilerPath @PluginArgs
if ($LASTEXITCODE -ne 0) {
    throw "KeePassGpgAgentPreset.dll compilation failed with exit code $LASTEXITCODE"
}

$TestSources = @(
    "src\PresetEntry.cs",
    "src\PresetProcessResult.cs",
    "src\PresetResult.cs",
    "src\GpgAgentPresetter.cs",
    "src\GpgPresetProcess.cs",
    "tests\GpgAgentPresetterTests.cs"
) | ForEach-Object { Join-Path $Root $_ }

$TestArgs = @(
    "/nologo",
    "/target:exe",
    "/optimize+",
    "/warn:4",
    "/warnaserror+",
    "/out:$TestExe",
    "/reference:System.dll",
    "/reference:System.Core.dll"
) + $TestSources

& $CompilerPath @TestArgs
if ($LASTEXITCODE -ne 0) {
    throw "KeePassGpgAgentPreset.Tests.exe compilation failed with exit code $LASTEXITCODE"
}

& $TestExe
if ($LASTEXITCODE -ne 0) {
    throw "KeePassGpgAgentPreset unit tests failed with exit code $LASTEXITCODE"
}

if ($Install) {
    New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
    try {
        Copy-Item -LiteralPath $PluginDll -Destination (Join-Path $InstallDir "KeePassGpgAgentPreset.dll") -Force
    }
    catch [System.UnauthorizedAccessException] {
        throw "Access denied installing to $InstallDir. Rerun this command from an elevated PowerShell session."
    }

    Write-Host "Installed KeePassGpgAgentPreset.dll to $InstallDir"
}

Write-Host "Built $PluginDll"
