# Copyright (c) .NET Foundation and Contributors
# See LICENSE file in the project root for full license information.

function Get-ReadmeCodeMask
{
    param([string]$Content)

    $mask = $Content.ToCharArray()
    $markCode = {
        param([int]$start, [int]$length)
        for ($i = $start; $i -lt $start + $length; $i++)
        {
            if ($mask[$i] -ne "`r" -and $mask[$i] -ne "`n") { $mask[$i] = [char]0 }
        }
    }

    $fence = $null
    $fenceQuoteDepth = 0
    $paragraph = $false
    foreach ($line in [regex]::Matches($Content, '(?m)^.*(?:\n|$)'))
    {
        if ($line.Length -eq 0) { continue }
        $text = $line.Value.TrimEnd("`r", "`n")
        if ($null -ne $fence)
        {
            $fenceText = $text
            if ($fenceQuoteDepth -gt 0)
            {
                $quote = [regex]::Match($text, '^(?: {0,3}>[ \t]?){' + $fenceQuoteDepth + '}')
                if ($quote.Success) { $fenceText = $text.Substring($quote.Length) }
                else { $fence = $null }
            }
            if ($null -ne $fence)
            {
                & $markCode $line.Index $line.Length
                if ($fenceText -match ('^ {0,3}' + [regex]::Escape($fence.Substring(0, 1)) + '{' + $fence.Length + ',}[ \t]*$'))
                {
                    $fence = $null
                }
                continue
            }
            $paragraph = $false
        }

        $quoted = [regex]::Match($text, '^(?<quote>(?: {0,3}>[ \t]?)*)(?<body>.*)$')
        $body = $quoted.Groups['body'].Value
        if ($body -match '^ {0,3}(`{3,}|~{3,})')
        {
            $fence = $Matches[1]
            $fenceQuoteDepth = $quoted.Groups['quote'].Value.Replace(' ', '').Replace("`t", '').Length
            $paragraph = $false
            & $markCode $line.Index $line.Length
        }
        elseif ($body -match '^[ \t]*$')
        {
            $paragraph = $false
        }
        elseif ($body -match '^ {0,3}#{1,6}(?:[ \t]+|$)')
        {
            $paragraph = $false
        }
        elseif (-not $paragraph -and $body -match '^( {4}|\t)')
        {
            & $markCode $line.Index $line.Length
        }
        else
        {
            $paragraph = $true
        }
    }

    $blockMask = -join $mask
    foreach ($span in [regex]::Matches($blockMask, '(?<![\\`])(?:\\\\)*(?<ticks>`+)(?!`)(?:(?!(?<!`)\k<ticks>(?!`)|\r?\n[ \t]*\r?\n)[^\x00])*(?<!`)\k<ticks>(?!`)'))
    {
        if ($Content.Substring($span.Index, $span.Length) -ceq $span.Value)
        {
            & $markCode $span.Index $span.Length
        }
    }
    return -join $mask
}

function Update-ReadmeMatches
{
    param([string]$Content, [string]$Pattern, [scriptblock]$Replacement, [System.Text.RegularExpressions.RegexOptions]$Options = 'None')

    $mask = Get-ReadmeCodeMask $Content
    $result = [System.Text.StringBuilder]::new()
    $position = 0
    foreach ($match in [regex]::Matches($Content, $Pattern, $Options))
    {
        $url = $match.Groups['url']
        if ($mask[$match.Index] -eq [char]0 -or $mask.Substring($url.Index, $url.Length) -cne $url.Value) { continue }
        [void]$result.Append($Content.Substring($position, $match.Index - $position))
        [void]$result.Append((& $Replacement $match))
        $position = $match.Index + $match.Length
    }
    [void]$result.Append($Content.Substring($position))
    return $result.ToString()
}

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

        $replaceMarkdownUrl = {
            param($match)
            $url = $match.Groups['url'].Value
            $bracketed = $url.StartsWith('<') -and $url.EndsWith('>')
            if ($bracketed)
            {
                $url = $url.Substring(1, $url.Length - 2)
            }
            $unescapedUrl = [regex]::Replace($url, '\\([!-/:-@\[-`{-~])', '$1')
            $resolved = & $resolveUrl $unescapedUrl
            if ($resolved -ceq $unescapedUrl)
            {
                return $match.Value
            }
            if ($bracketed -or $resolved -match '[()]')
            {
                $resolved = '<' + $resolved + '>'
            }
            return $match.Groups['prefix'].Value + $resolved
        }
        $alt = '(?:\\[^\r\n]|[^\[\]\\\r\n]|\[(?:\\[^\r\n]|[^\[\]\\\r\n])*\])*'
        $destination = '(?:\\[!-/:-@\[-`{-~]|[^\\()\s<>]|\((?<depth>)|\)(?<-depth>))+(?(depth)(?!))'
        $content = Update-ReadmeMatches $content ('(?<prefix>!\[' + $alt + '\]\([ \t]*)(?<url><(?:\\[^\r\n]|[^<>\r\n])+>|' + $destination + ')(?=[ \t]*(?:\)|["'']))') $replaceMarkdownUrl
        $content = Update-ReadmeMatches $content '(?<prefix><img\b[^>]*?\bsrc\s*=\s*["''])(?<url>[^"'']+)' {
            param($match)
            return $match.Groups['prefix'].Value + (& $resolveUrl $match.Groups['url'].Value)
        } ([System.Text.RegularExpressions.RegexOptions]::IgnoreCase)

        $imageReferences = @{}
        $mask = Get-ReadmeCodeMask $content
        foreach ($match in [regex]::Matches($content, ('!\[(?<alt>' + $alt + ')\](?:\[(?<id>[^\]\r\n]*)\]|(?![\[(]))')))
        {
            if ($mask[$match.Index] -eq [char]0) { continue }
            $id = $match.Groups['id'].Value
            if ($id -eq '') { $id = $match.Groups['alt'].Value }
            if ($id -ne '') { $imageReferences[($id.Trim() -replace '\s+', ' ').ToLowerInvariant()] = $true }
        }
        $content = Update-ReadmeMatches $content '(?m)^(?<prefix>[ \t]*\[(?<id>[^\]\r\n]+)\]:[ \t]*)(?<url><[^>\r\n]+>|[^\s>]+)' {
            param($match)
            if ($imageReferences.ContainsKey(($match.Groups['id'].Value.Trim() -replace '\s+', ' ').ToLowerInvariant()))
            {
                return & $replaceMarkdownUrl $match
            }
            return $match.Value
        }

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
