# Copyright (c) .NET Foundation and Contributors
# See LICENSE file in the project root for full license information.

function Update-PackageReadme
{
    param(
        [Parameter(Mandatory = $true)][string]$PackagePath,
        [Parameter(Mandatory = $true)][string]$NuspecPath,
        [Parameter(Mandatory = $true)][string]$RepositoryRoot,
        [Parameter(Mandatory = $true)][string]$Revision
    )

    [xml]$nuspec = [System.IO.File]::ReadAllText($NuspecPath)
    $readmePath = [string]$nuspec.package.metadata.readme
    if ([string]::IsNullOrWhiteSpace($readmePath))
    {
        return
    }

    $readmePath = $readmePath.Replace('\', '/')
    $sourceFiles = @($nuspec.package.files.file | Where-Object {
        $target = ([string]$_.target).Replace('\', '/')
        $sourceName = [System.IO.Path]::GetFileName(([string]$_.src).Replace('\', '/'))
        if ($target.EndsWith('/'))
        {
            $target += $sourceName
        }
        $target -ieq $readmePath
    })
    if ($sourceFiles.Count -ne 1)
    {
        throw "Expected one source for '$readmePath' in '$NuspecPath', found $($sourceFiles.Count)."
    }

    $sourcePath = [System.IO.Path]::GetFullPath((Join-Path (Split-Path $NuspecPath) $sourceFiles[0].src))
    $separator = [System.IO.Path]::DirectorySeparatorChar
    $rootPath = [System.IO.Path]::GetFullPath($RepositoryRoot).TrimEnd($separator) + $separator
    $pathComparison = if ($separator -eq '\') { [System.StringComparison]::OrdinalIgnoreCase } else { [System.StringComparison]::Ordinal }
    if (-not $sourcePath.StartsWith($rootPath, $pathComparison))
    {
        throw "README source '$sourcePath' is outside the repository."
    }

    $rootUri = [Uri]("https://raw.githubusercontent.com/nanoframework/nanoFramework.IoT.Device/$Revision/")
    $relativeSource = $sourcePath.Substring($rootPath.Length).Replace('\', '/')
    $lastSlash = $relativeSource.LastIndexOf('/')
    $relativeDirectory = if ($lastSlash -ge 0) { $relativeSource.Substring(0, $lastSlash + 1) } else { '' }
    $readmeUri = [Uri]::new($rootUri, $relativeDirectory)

    $resolveUrl = {
        param([string]$url)
        if ($url -match '^(?:[a-z][a-z0-9+.-]*:|//|#|\?)')
        {
            return $url
        }
        if ($url.StartsWith('/'))
        {
            return ([Uri]::new($rootUri, $url.TrimStart('/'))).AbsoluteUri
        }
        return ([Uri]::new($readmeUri, $url)).AbsoluteUri
    }

    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::Open($PackagePath, [System.IO.Compression.ZipArchiveMode]::Update)
    try
    {
        $entry = $archive.GetEntry($readmePath)
        if ($null -eq $entry)
        {
            throw "Package '$PackagePath' does not contain '$readmePath'."
        }

        $reader = [System.IO.StreamReader]::new($entry.Open())
        try { $content = $reader.ReadToEnd() }
        finally { $reader.Dispose() }

        $replaceUrl = {
            param($match)
            $url = $match.Groups['url'].Value
            if ($url.StartsWith('<') -and $url.EndsWith('>'))
            {
                return $match.Groups['prefix'].Value + '<' + (& $resolveUrl $url.Substring(1, $url.Length - 2)) + '>'
            }
            return $match.Groups['prefix'].Value + (& $resolveUrl $url)
        }
        $content = [regex]::Replace($content, '(?<prefix>!\[[^\]\r\n]*\]\([ \t]*)(?<url><[^>\r\n]+>|[^\s)]+)(?=[ \t]*(?:\)|["'']))', $replaceUrl)
        $content = [regex]::Replace($content, '(?<prefix><img\b[^>]*?\bsrc\s*=\s*["''])(?<url>[^"'']+)', $replaceUrl, [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)

        $imageReferences = @{}
        foreach ($match in [regex]::Matches($content, '!\[(?<alt>[^\]\r\n]+)\](?:\[(?<id>[^\]\r\n]*)\]|(?![\[(]))'))
        {
            $id = $match.Groups['id'].Value
            if ($id -eq '') { $id = $match.Groups['alt'].Value }
            $imageReferences[$id.Trim().ToLowerInvariant()] = $true
        }
        $content = [regex]::Replace($content, '(?m)^(?<prefix>[ \t]*\[(?<id>[^\]\r\n]+)\]:[ \t]*)(?<url><[^>\r\n]+>|[^\s>]+)', {
            param($match)
            if ($imageReferences.ContainsKey($match.Groups['id'].Value.Trim().ToLowerInvariant()))
            {
                return & $replaceUrl $match
            }
            return $match.Value
        })

        $entry.Delete()
        $entry = $archive.CreateEntry($readmePath)
        $writer = [System.IO.StreamWriter]::new($entry.Open(), [System.Text.UTF8Encoding]::new($false))
        try { $writer.Write($content) }
        finally { $writer.Dispose() }
    }
    finally
    {
        $archive.Dispose()
    }
}
