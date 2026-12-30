# Copyright (c) .NET Foundation and Contributors
# See LICENSE file in the project root for full license information.

# This PS checks what binding need to be build in a PR or regular commit and takes care of performing the various checks and build the solution

# setup msbuild
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -property installationPath
if ($msbuild)
{
    $msbuild = join-path $msbuild 'MSBuild\Current\Bin\amd64\MSBuild.exe'
}

# prepare GitHub API headers using token auth
$headers = @{
    Authorization = "token $env:MY_GITHUBTOKEN"
    'User-Agent'  = 'azure-pipelines'
    Accept        = 'application/vnd.github+json'
}

if($env:DEVICE_TO_BUILD -eq "")
{
    if($null -ne $env:System_PullRequest_PullRequestId)
    {
        "" | Write-Host -ForegroundColor Yellow
        "**********************" | Write-Host -ForegroundColor Yellow
        "* Building from a PR *" | Write-host -ForegroundColor Yellow
        "**********************" | Write-Host -ForegroundColor Yellow
        "" | Write-Host -ForegroundColor Yellow

        # get files changed in PR
        $pageCounter = 1

        do
        {
            "##[debug] INFO: iteration $pageCounter" | Write-Host

            $batch = Invoke-RestMethod `
                        -Uri "https://api.github.com/repos/nanoframework/nanoFramework.IoT.Device/pulls/$env:System_PullRequest_PullRequestNumber/files?per_page=100&page=$pageCounter" `
                        -Headers $headers `
                        -Method GET

            if($null -eq $commit)
            {
                $commit = $batch
            }
            else
            {
                $commit += $batch
            }
            
            $pageCounter++

        } until ($batch.Count -eq 0)

        # filter removed files              
        $files = $commit.where{$_.status -ne 'removed'}
    }
    else
    {
        "" | Write-Host -ForegroundColor Yellow
        "*****************************************************************" | Write-Host -ForegroundColor Yellow
        "* Building from commit $env:Build_SourceVersion *" | Write-host -ForegroundColor Yellow
        "*****************************************************************" | Write-Host -ForegroundColor Yellow
        "" | Write-Host -ForegroundColor Yellow

        # get files changed in the commit
        $pageCounter = 1

        do
        {
            "##[command] Get API file change page: $pageCounter" | Write-Host

            $batch = Invoke-RestMethod `
                        -Uri "https://api.github.com/repos/nanoframework/nanoFramework.IoT.Device/commits/$env:Build_SourceVersion`?per_page=100&page=$pageCounter" `
                        -Headers $headers `
                        -Method GET

            if($null -eq $commit)
            {
                $commit = $batch.files
            }
            else
            {
                $commit += $batch.files
            }
            
            $pageCounter++

        } until ($batch.files.Count -eq 0)

        # filter removed files              
        $files = $commit.where{$_.status -ne 'removed' -and $_.filename -match '(devices)'}
    }

    # get file names only (filter out samples folders)
    $files1 = $files | ForEach-Object {$_.filename} | Where-Object {$_ -match '^((?!samples).)*$'} 

    if($null -eq $files1)
    {
        Write-host "No 'bindings' to build"
        exit
    }

    Write-host "##[group] Files changed:"
    $files1 | ForEach-Object { Write-host $_ }
    Write-host "##[endgroup]"

    # pattern to select device folder name
    $pattern = '(devices\/)(?<folder>[a-zA-Z0-9._]+)(?>\/)'

    # filter out the collection
    $results = [Regex]::Matches($files1, $pattern)

    # get unique folder names
    $deviceFolders = $results | Sort-Object | Select-Object | Foreach-Object {$_.Groups["folder"].Value} | Get-Unique 

    Write-Host "Found $($deviceFolders.count) package(s) to build"
}
elseif($env:DEVICE_TO_BUILD -eq "ALL")
{
    Write-Host "Building 'all' packages"

    $files = (Get-ChildItem -Path "$env:BUILD_SOURCESDIRECTORY\nanoFramework.IoT.Device\devices\" -Include "*.sln", "*.slnx" -Recurse)
    $deviceFolders = $files | Foreach-Object {$_.Directory.Name} | Sort-Object -Unique
}
else
{
    # build for a specific device

    $deviceFolders = New-Object System.Collections.ArrayList
    $deviceFolders.Add("$env:DEVICE_TO_BUILD")
}

# Resolve folders containing shared project items to the bindings that import them.
# Shared projects are compiled into their consumers and aren't packages themselves.
$devicesPath = "$env:BUILD_SOURCESDIRECTORY\nanoFramework.IoT.Device\devices"
$resolvedDeviceFolders = @()

foreach ($folder in $deviceFolders)
{
    $folderPath = Join-Path $devicesPath $folder
    $solution = Get-ChildItem -Path $folderPath -Include "$folder.sln", "$folder.slnx" -Recurse

    if ($null -ne $solution)
    {
        $resolvedDeviceFolders += $folder
        continue
    }

    $sharedProjectItems = Get-ChildItem -Path $folderPath -Filter "*.projitems" -Recurse
    $importingFolders = foreach ($projectItems in $sharedProjectItems)
    {
        Get-ChildItem -Path $devicesPath -Filter "*.nfproj" -Recurse |
            Select-String -SimpleMatch $projectItems.Name |
            ForEach-Object {
                $_.Path.Substring($devicesPath.Length).TrimStart('\').Split('\')[0]
            }
    }

    if ($null -eq $importingFolders)
    {
        $resolvedDeviceFolders += $folder
    }
    else
    {
        $resolvedDeviceFolders += $importingFolders
    }
}

$deviceFolders = $resolvedDeviceFolders | Sort-Object -Unique

# flag for any build 'failure'
$buildFailed = $false


write-host "##[section] Processing devices..."
foreach ($folder in $deviceFolders)
{
    "" | Write-Host -ForegroundColor Yellow
    "***********************" | Write-Host -ForegroundColor Yellow
    "##[group] Processing binding '$folder'..." | Write-Host -ForegroundColor Yellow
    "***********************" | Write-Host -ForegroundColor Yellow
    "" | Write-Host -ForegroundColor Yellow
    
    # try to find the solution
    $solutionCandidates = Get-ChildItem -Path "$env:BUILD_SOURCESDIRECTORY\nanoFramework.IoT.Device\devices\$folder\" -Include "$folder.sln", "$folder.slnx" -Recurse
    $solutionFile = $solutionCandidates |
        Sort-Object @{ Expression = { if ($_.Extension -eq ".sln") { 0 } else { 1 } } }, FullName |
        Select-Object -First 1

    if($null -eq $solutionFile)
    {
        "" | Write-Host -ForegroundColor Red
        "*****************************************" | Write-Host -ForegroundColor Red
        "##[error] >>>ERROR: Couldn't find any solution files!"  | Write-Host -ForegroundColor Red
        throw "Couldn't find the solution for '$folder'..."
    }
    else
    {
        "" | Write-Host -ForegroundColor Yellow
        "##[command] INFO: Processing '$solutionFile'" | Write-Host -ForegroundColor Yellow
        "" | Write-Host -ForegroundColor Yellow
    }

    # try to find the nuspec
    $nuspecFile = Get-ChildItem -Path "$env:BUILD_SOURCESDIRECTORY\nanoFramework.IoT.Device\devices\$folder\" -Include "$folder.nuspec" -Recurse
    $nuspecFiles = @($nuspecFile)

    # Text2Speech produces separate core and language packages from one solution.
    if ($folder -eq "Text2Speech")
    {
        $nuspecFiles = @(Get-ChildItem -Path "$env:BUILD_SOURCESDIRECTORY\nanoFramework.IoT.Device\devices\$folder\" -Filter "$folder*.nuspec" -File -Recurse)
    }

    if($null -eq $nuspecFile)
    {
        "" | Write-Host -ForegroundColor Red
        "*****************************************" | Write-Host -ForegroundColor Red
        "##[error] >>>ERROR: Couldn't find the nuspec file!"  | Write-Host -ForegroundColor Red
        throw "Couldn't find the nuspec for '$folder'..."
    }
    else
    {
        "##[command] INFO: nuspec file is: '$nuspecFile'" | Write-Host -ForegroundColor Yellow
    }

    # need to restore NuGets first
    if ($solutionFile.Extension -eq ".slnx")
    {
        write-host "##[command] Performing msbuild restore for '$solutionFile'."
        & "$msbuild" "$solutionFile" /t:Restore /p:RestorePackagesConfig=true
    }
    else
    {
        write-host "##[command] Performing nuget restore for '$solutionFile'."
        nuget restore $solutionFile
    }

    if (-not $?)
    { 
        "" | Write-Host -ForegroundColor Red
        "*****************************************" | Write-Host -ForegroundColor Red
        "##[error] >>>ERROR: Couldn't restore solution: '$solutionFile'!"  | Write-Host -ForegroundColor Red
        throw "Error restoring '$solutionFile'"
	# set flag
        $buildFailed = $true    
    }

    #################################################################
    ### Some bindings reference other bindings or helper projects ###
    ### These need to be restored otherwise the build will fail   ###
    #################################################################

    # restore the solution of every other binding that has a project included in this one,
    # as each project expects its packages in its own binding folder
    $helperFolders = [Regex]::Matches((Get-Content $solutionFile.FullName -Raw), '"\.\.[\\/](?<folder>[a-zA-Z0-9._]+)[\\/][^"]*\.nfproj"') |
        ForEach-Object { $_.Groups["folder"].Value } |
        Where-Object { $_ -ne $folder } |
        Sort-Object -Unique

    foreach ($helperFolder in $helperFolders)
    {
        $helperSolution = Get-ChildItem -Path "$env:BUILD_SOURCESDIRECTORY\nanoFramework.IoT.Device\devices\$helperFolder\" -Include "$helperFolder.sln", "$helperFolder.slnx" -Recurse |
            Sort-Object @{ Expression = { if ($_.Extension -eq ".sln") { 0 } else { 1 } } }, FullName |
            Select-Object -First 1

        if ($null -eq $helperSolution)
        {
            throw "Couldn't find $helperFolder solution (.sln or .slnx)."
        }

        write-host "##[command] Restoring helper solution '$helperSolution'."

        if ($helperSolution.Extension -eq ".slnx")
        {
            & "$msbuild" "$helperSolution" /t:Restore /p:RestorePackagesConfig=true
        }
        else
        {
            nuget restore $helperSolution
        }

        if (-not $?)
        {
            "" | Write-Host -ForegroundColor Red
            "*****************************************" | Write-Host -ForegroundColor Red
            "##[error] >>>ERROR: Couldn't restore helper solution: '$helperSolution'!" | Write-Host -ForegroundColor Red
            throw "Error restoring helper solution '$helperSolution'"
        }
    }

    ### done handling references to other bindings or helper libs ###
    #################################################################

    try
    {
        Clear-Variable LastExitCode

        "##[command] INFO: Performing versions check..." | Write-Host 

        ########################
        # perform versions check

        foreach ($packageNuspec in $nuspecFiles)
        {
            if($null -ne $env:System_PullRequest_PullRequestId)
            {
                # this is a PR build, perform analysis on nuspec dependencies
                write-host "##[command] Running nanovc for PR (analyse nuspec) on '$($packageNuspec.FullName)'."
                nanovc --working-directory $env:BUILD_SOURCESDIRECTORY\nanoFramework.IoT.Device\devices\$folder --solution-to-check $solutionFile.FullName --nuspec-file $packageNuspec.FullName --analyse-nuspec
            }
            else
            {
                write-host "##[command] Running nanovc on '$($packageNuspec.FullName)'."
                nanovc --working-directory $env:BUILD_SOURCESDIRECTORY\nanoFramework.IoT.Device\devices\$folder --solution-to-check $solutionFile.FullName --nuspec-file $packageNuspec.FullName
            }

            if($LASTEXITCODE -ne 0)
            {
                break
            }
        }

        if($LASTEXITCODE -eq 0)
        {
            "" | Write-Host -ForegroundColor Yellow
            "##[command] INFO: Building '$solutionFile'" | Write-Host -ForegroundColor Yellow
            "" | Write-Host -ForegroundColor Yellow

            #############
            # get version
            $nbgvArgs = @('get-version', '-p', "$env:BUILD_SOURCESDIRECTORY\nanoFramework.IoT.Device\devices\$folder", '-f', 'json')
            $versionData = & 'nbgv' $nbgvArgs | ConvertFrom-Json

            $versionReplacement = "-g"+$versionData.GitCommitIdShort
            $MyNuGetVersion = $versionData.NuGetPackageVersion -replace $versionReplacement, ""

            # replace preview with alpha if this is a PR build
            if($null -ne $env:System_PullRequest_PullRequestId)
            {
                # mix PR and VersionHeight
                $alphaNumber = [int]$env:System_PullRequest_PullRequestNumber + $versionData.VersionHeight;
        
                $alphaPrString = "-alpha." + $alphaNumber.ToString()
                $MyNuGetVersion = $MyNuGetVersion+$alphaPrString
            }
        
            Write-Host "##[debug] NuGet build is: $MyNuGetVersion"
            Write-Host "##[debug] Assembly version is: "+$versionData.AssemblyVersion

            ################
            # build solution
            write-host "##[command] Running msbuild."
            & "$msbuild" "$solutionFile" /verbosity:normal /p:Configuration=Release /p:Platform="Any CPU" /p:PublicRelease=true
            if (-not $?) { throw "Error building '$solutionFile'" }

            ###############
            # package NuGet
            foreach ($packageNuspec in $nuspecFiles)
            {
                write-host "##[command] Running nuget pack for '$($packageNuspec.FullName)'."
                nuget pack $packageNuspec.FullName -Version $MyNuGetVersion -Symbols -SymbolPackageFormat snupkg -properties commit="$Build_SourceVersion" -OutputDirectory $env:Agent_TempDirectory
                if (-not $?) { throw "Error packaging '$packageNuspec'" }
            }
        }
        else
        {
            "" | Write-Host -ForegroundColor Red
            "*****************************************" | Write-Host -ForegroundColor Red
            "##[error] >>>ERROR: build failed, check output <<<" | Write-Host -ForegroundColor Red
            "*****************************************" | Write-Host -ForegroundColor Red
            "" | Write-Host -ForegroundColor Red
            "Exception was: $_" | Write-Host -ForegroundColor Red
            "" | Write-Host -ForegroundColor Red

            # set flag
            $buildFailed = $true                  
        }
    }
    catch
    {
        "" | Write-Host -ForegroundColor Red
        "*****************************************" | Write-Host -ForegroundColor Red
        "##[error] >>>ERROR: build failed, check output <<<" | Write-Host -ForegroundColor Red
        "*****************************************" | Write-Host -ForegroundColor Red
        "" | Write-Host -ForegroundColor Red

        "" | Write-Host -ForegroundColor Red
        "##[error] Thown Exception was: $_" | Write-Host -ForegroundColor Red
        "" | Write-Host -ForegroundColor Red

        # set flag
        $buildFailed = $true
    }
    write-host "##[endgroup]"
}

if($buildFailed)
{
    "********************************" | Write-Host -ForegroundColor Red
    "##[error] Check >>>ERROR<<< messages above" | Write-Host -ForegroundColor Red
    "********************************" | Write-Host -ForegroundColor Red

    exit 1
}
