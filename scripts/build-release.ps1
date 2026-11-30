param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[0-9]{4}\.([1-9]|1[0-2])\.[1-9][0-9]*(-nightly\.[0-9]{8}\.[0-9]{4}\.[0-9]+\.[1-9][0-9]*)?$')]
    [string] $Version,
    [Parameter(Mandatory = $true)]
    [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $output) {
    throw "Das Ausgabeverzeichnis existiert bereits: $output"
}
New-Item -ItemType Directory -Path $output | Out-Null
$publish = Join-Path $output 'package'
$archive = Join-Path $output "ER-MKV-Remux-$Version-win-x64.zip"
$assemblyVersion = ($Version -split '-nightly\.')[0]

Push-Location $root
try {
    dotnet build .\ER-MKV-Remux.sln -c Release --disable-build-servers -p:UseSharedCompilation=false
    if ($LASTEXITCODE -ne 0) { throw 'Solution-Build fehlgeschlagen.' }
    dotnet run --project .\tests\ER.MkvRemux.Tests -c Release --no-build
    if ($LASTEXITCODE -ne 0) { throw 'Anwendungstests fehlgeschlagen.' }
    python -m unittest discover -s tests -p test_release_version.py
    if ($LASTEXITCODE -ne 0) { throw 'Versionstests fehlgeschlagen.' }
    dotnet publish .\src\ER.MkvRemux.Gui\ER.MkvRemux.Gui.csproj -c Release -r win-x64 --self-contained true `
        --disable-build-servers -p:UseSharedCompilation=false -p:Version=$assemblyVersion `
        -p:InformationalVersion=$Version -p:IncludeSourceRevisionInInformationalVersion=false -o $publish
    if ($LASTEXITCODE -ne 0) { throw 'GUI-Publish fehlgeschlagen.' }
    Get-ChildItem -LiteralPath $publish -Filter '*.pdb' -File -Recurse | Remove-Item -Force
    if (Get-ChildItem -LiteralPath $publish -Filter '*.pdb' -File -Recurse) {
        throw 'Debugsymbole dürfen nicht im Releasepaket enthalten sein.'
    }
    foreach ($file in @('ER.MkvRemux.Gui.exe', 'ER.MkvRemux.Gui.dll', 'ER.MkvRemux.Gui.runtimeconfig.json', 'hostfxr.dll')) {
        if (-not (Test-Path -LiteralPath (Join-Path $publish $file) -PathType Leaf)) {
            throw "Benötigte Paketdatei fehlt: $file"
        }
    }
    if ((Get-Item -LiteralPath (Join-Path $publish 'ER.MkvRemux.Gui.dll')).VersionInfo.ProductVersion -ne $Version) {
        throw 'Die eingebettete Informationsversion stimmt nicht mit der Release-Version überein.'
    }
    Copy-Item -LiteralPath .\LICENSE -Destination (Join-Path $publish 'LICENSE')
    Copy-Item -LiteralPath .\docs\PACKAGE-README.txt -Destination (Join-Path $publish 'README.txt')
    $licenses = Join-Path $publish 'licenses'
    New-Item -ItemType Directory -Path $licenses | Out-Null
    Copy-Item -LiteralPath .\licenses\DiscUtils-LICENSE.txt -Destination $licenses
    $assets = Get-Content -Raw -LiteralPath .\src\ER.MkvRemux.Gui\obj\project.assets.json | ConvertFrom-Json
    $packageRoots = @($assets.packageFolders.PSObject.Properties.Name)
    $dependencies = @($assets.project.frameworks.'net10.0-windows'.downloadDependencies)
    foreach ($item in @(
        @{ Package = 'Microsoft.NETCore.App.Runtime.win-x64'; Files = @('LICENSE.TXT', 'THIRD-PARTY-NOTICES.TXT') },
        @{ Package = 'Microsoft.WindowsDesktop.App.Runtime.win-x64'; Files = @('LICENSE') }
    )) {
        $dependency = @($dependencies | Where-Object { $_.name -eq $item.Package })
        if ($dependency.Count -ne 1 -or $dependency[0].version -notmatch '^\[([^,]+),\s*\1\]$') {
            throw "Runtime-Paketversion nicht eindeutig: $($item.Package)"
        }
        $packageVersion = $Matches[1]
        foreach ($file in $item.Files) {
            $relative = Join-Path (Join-Path $item.Package.ToLowerInvariant() $packageVersion) $file
            $found = @($packageRoots | ForEach-Object { Join-Path $_ $relative } | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf })
            if ($found.Count -ne 1) { throw "Runtime-Lizenzdatei nicht eindeutig: $relative" }
            Copy-Item -LiteralPath $found[0] -Destination (Join-Path $licenses "$($item.Package)-$file")
        }
    }
    Set-Content -LiteralPath (Join-Path $publish 'VERSION.txt') -Value $Version -Encoding ascii
    Compress-Archive -Path (Join-Path $publish '*') -DestinationPath $archive
    $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    Set-Content -LiteralPath "$archive.sha256" -Value "$hash  $([IO.Path]::GetFileName($archive))" -Encoding ascii
    Write-Output "Paket: $archive"
}
finally {
    Pop-Location
}
