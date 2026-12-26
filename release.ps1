#Requires -Version 7
<#
.SYNOPSIS
  Builds the release zip. With -Publish, also creates the GitHub release.
.EXAMPLE
  .\release.ps1
  .\release.ps1 -Publish -Notes "First release."
#>
param(
    [switch]$Publish,
    [string]$Notes
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$version = ([xml](Get-Content BetterCamera.csproj -Raw)).SelectSingleNode('//Version').InnerText
$tag = "v$version"
if (-not (Select-String -Path src\Plugin.cs -Pattern "`"Better Camera`", `"$version`"" -SimpleMatch -Quiet)) {
    throw "BetterCamera.csproj says $version, but the BepInPlugin line in src\Plugin.cs doesn't match."
}

if ($Publish) {
    if (git status --porcelain) { throw 'Commit your changes first.' }
    git fetch --quiet --tags origin
    if ($LASTEXITCODE) { throw 'Could not reach GitHub.' }
    if ((git rev-parse HEAD) -ne (git rev-parse origin/main)) { throw 'HEAD is not the same as origin/main. Push or pull first.' }
    if (git tag --list $tag) { throw "$tag already exists. Raise the version in BetterCamera.csproj and src\Plugin.cs." }
}

dotnet build -c Release --no-incremental --nologo -v q
if ($LASTEXITCODE) { throw 'Build failed.' }

# Laid out from the folder with DawnOfWar4.exe, for both Vortex and manual installs.
$stage = 'bin\package'
$plugin = "$stage\BepInEx\plugins\BetterCamera"
$zip = "bin\BetterCamera-$version.zip"
Remove-Item $stage, $zip -Recurse -Force -ErrorAction Ignore
New-Item -ItemType Directory $plugin | Out-Null
Copy-Item bin\Release\BetterCamera.dll, LICENSE $plugin
Compress-Archive "$stage\BepInEx" $zip
Write-Host "Created $zip"

if ($Publish) {
    [string[]]$notesArgs = if ($Notes) { '--notes', $Notes } else { '--generate-notes' }
    gh release create $tag $zip --target (git rev-parse HEAD) --title "Better Camera $version" @notesArgs
    if ($LASTEXITCODE) { throw 'Could not create the GitHub release.' }
}
