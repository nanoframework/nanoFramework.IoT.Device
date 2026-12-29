# Copyright (c) .NET Foundation and Contributors
# See LICENSE file in the project root for full license information.

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\..\.pipeline-assets\Update-PackageReadme.ps1"
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$testRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("package-readme-tests-" + [guid]::NewGuid())
try
{
    $device = Join-Path $testRoot 'devices\Example'
    $nested = Join-Path $device 'Languages\English'
    New-Item -ItemType Directory -Path $nested -Force | Out-Null
    $source = Join-Path $device 'README.md'
    $nuspec = Join-Path $nested 'Example.nuspec'
    $package = Join-Path $testRoot 'Example.nupkg'
    $original = @'
![one](./image.png)
![other](../Other/image.png "title")
![nested](<images/a%20b.png> "title")
![spaces](<images/a b.png>)
![external](https://example.com/image.png)
![protocol](//example.com/image.png)
<img src="images/picture.svg" alt="image">
![reference][photo]
[photo]: ../Other/photo.png "photo"
![shortcut]
[shortcut]: <images/ref image.png>
[link]: ./not-an-image.md
'@
    [System.IO.File]::WriteAllText($source, $original)
    [System.IO.File]::WriteAllText($nuspec, @'
<package><metadata><readme>docs/README.md</readme></metadata><files>
<file src="..\..\README.md" target="docs/README.md" />
</files></package>
'@)
    $zip = [System.IO.Compression.ZipFile]::Open($package, [System.IO.Compression.ZipArchiveMode]::Create)
    try
    {
        $entry = $zip.CreateEntry('docs/README.md')
        $writer = [System.IO.StreamWriter]::new($entry.Open())
        try { $writer.Write($original) }
        finally { $writer.Dispose() }
        $writer = [System.IO.StreamWriter]::new($zip.CreateEntry('lib/assembly.dll').Open())
        try { $writer.Write('assembly') }
        finally { $writer.Dispose() }
    }
    finally { $zip.Dispose() }

    Update-PackageReadme -PackagePath $package -NuspecPath $nuspec -RepositoryRoot $testRoot -Revision 'abc123'
    Update-PackageReadme -PackagePath $package -NuspecPath $nuspec -RepositoryRoot $testRoot -Revision 'abc123'
    $zip = [System.IO.Compression.ZipFile]::OpenRead($package)
    try
    {
        $reader = [System.IO.StreamReader]::new($zip.GetEntry('docs/README.md').Open())
        try { $actual = $reader.ReadToEnd() }
        finally { $reader.Dispose() }
        $reader = [System.IO.StreamReader]::new($zip.GetEntry('lib/assembly.dll').Open())
        try { if ($reader.ReadToEnd() -cne 'assembly') { throw 'Other package content was changed.' } }
        finally { $reader.Dispose() }
    }
    finally { $zip.Dispose() }
    $base = 'https://raw.githubusercontent.com/nanoframework/nanoFramework.IoT.Device/abc123/devices'
    $expected = $original.Replace('./image.png', "$base/Example/image.png").
        Replace('../Other/image.png', "$base/Other/image.png").
        Replace('images/a%20b.png', "$base/Example/images/a%20b.png").
        Replace('images/a b.png', "$base/Example/images/a%20b.png").
        Replace('images/picture.svg', "$base/Example/images/picture.svg").
        Replace('../Other/photo.png', "$base/Other/photo.png").
        Replace('images/ref image.png', "$base/Example/images/ref%20image.png")
    if ($actual -cne $expected) { throw "Unexpected packaged README:`n$actual" }
    if ([System.IO.File]::ReadAllText($source) -cne $original) { throw 'Source README was changed.' }

    Write-Host 'Package README tests passed.'
}
finally
{
    if (Test-Path -LiteralPath $testRoot) { Remove-Item -LiteralPath $testRoot -Recurse -Force }
}
