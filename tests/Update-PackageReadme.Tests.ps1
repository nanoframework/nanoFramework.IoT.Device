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
![photo [example]](./nested.png)
![escaped](./image\(1\).png)
![balanced](./image(1).png "title")
![deep](./image(a(b)c).png)
![absolute](https://example.com/image\(1\).png)
![external](https://example.com/image.png)
![protocol](//example.com/image.png)
<img src="images/picture.svg" alt="image">
<img src="images/a\(1\).png">
![reference][photo]
[photo]: ../Other/photo.png "photo"
![][empty]
[empty]: ./empty.png
![space][image  one]
[Image one]: ./label.png
![ref][escaped-ref]
[escaped-ref]: ./ref\(1\).png
![shortcut]
[shortcut]: <images/ref image.png>
[link]: ./not-an-image.md
`![code](./inline-code.png)` and ![live](./live.png)
`![only-code][inline-only]`
[inline-only]: ./inline-only.png
\\`![code](./escaped-backslashes-code.png)`
`` ![code](./double-code.png) ` inner ` ``
`multiline
![code](./multiline-code.png)
<img src="./multiline-html.png">`
```markdown
![code](./fenced.png)
<img src="./fenced-html.png">
![hidden][code-label]
[code-label]: ./code-label.png
```
~~~markdown
![code](./tilde.png)
~~~
    ![code](./indented.png)
![visible][fenced-definition]
```
[fenced-definition]: ./definition-code.png
```

> ~~~markdown
> ![code](./quoted-code.png)
> ~~~
> ![live](./quoted-live.png)

> > ~~~
> > ![code](./nested-quoted-code.png)
> > ~~~
> ![live](./outer-quote.png)

> ~~~
> ![code](./unclosed-quoted-code.png)
![live](./after-unclosed-quote.png)

Description
    ![live](./paragraph-continuation.png)

`multiline
    continuation
![code](./indented-span.png)`

    ![code](./actual-indented-code.png)

# Heading
    ![code](./after-heading-code.png)

Press the ` key.

![live](./between-paragraphs.png)

Use ` again.

![the `sensor`](./formatted-alt.png)
![the `sensor`][formatted-ref]
[formatted-ref]: ./formatted-ref.png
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
        Replace('![photo [example]](./nested.png)', "![photo [example]]($base/Example/nested.png)").
        Replace('![escaped](./image\(1\).png)', "![escaped](<$base/Example/image(1).png>)").
        Replace('![balanced](./image(1).png "title")', "![balanced](<$base/Example/image(1).png> `"title`")").
        Replace('![deep](./image(a(b)c).png)', "![deep](<$base/Example/image(a(b)c).png>)").
        Replace('images/picture.svg', "$base/Example/images/picture.svg").
        Replace('<img src="images/a\(1\).png">', "<img src=`"$base/Example/images/a/(1/).png`">").
        Replace('../Other/photo.png', "$base/Other/photo.png").
        Replace('[empty]: ./empty.png', "[empty]: $base/Example/empty.png").
        Replace('[Image one]: ./label.png', "[Image one]: $base/Example/label.png").
        Replace('[escaped-ref]: ./ref\(1\).png', "[escaped-ref]: <$base/Example/ref(1).png>").
        Replace('images/ref image.png', "$base/Example/images/ref%20image.png").
        Replace('![live](./live.png)', "![live]($base/Example/live.png)").
        Replace('![live](./quoted-live.png)', "![live]($base/Example/quoted-live.png)").
        Replace('![live](./outer-quote.png)', "![live]($base/Example/outer-quote.png)").
        Replace('![live](./after-unclosed-quote.png)', "![live]($base/Example/after-unclosed-quote.png)").
        Replace('![live](./paragraph-continuation.png)', "![live]($base/Example/paragraph-continuation.png)").
        Replace('![live](./between-paragraphs.png)', "![live]($base/Example/between-paragraphs.png)").
        Replace('![the `sensor`](./formatted-alt.png)', ('![the `sensor`](' + "$base/Example/formatted-alt.png)")).
        Replace('[formatted-ref]: ./formatted-ref.png', "[formatted-ref]: $base/Example/formatted-ref.png")
    if ($actual -cne $expected) { throw "Unexpected packaged README:`n$actual" }
    if ([System.IO.File]::ReadAllText($source) -cne $original) { throw 'Source README was changed.' }

    Write-Host 'Package README tests passed.'
}
finally
{
    if (Test-Path -LiteralPath $testRoot) { Remove-Item -LiteralPath $testRoot -Recurse -Force }
}
