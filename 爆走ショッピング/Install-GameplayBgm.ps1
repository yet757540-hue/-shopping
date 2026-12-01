$ErrorActionPreference = 'Stop'

# Source and terms: https://foc.kobat-music.com/2022/06/dotabata.html
$sourceUrl = 'https://dl.kobat-music.com/music/0010/Dotabata.zip'
$clipName = 'Dotabata_C-Loop.mp3'
$destinationDirectory = Join-Path $PSScriptRoot 'Assets/Resources/GameplayAudio'
$destination = Join-Path $destinationDirectory $clipName

if (Test-Path -LiteralPath $destination -PathType Leaf) {
    Write-Output "Gameplay BGM already installed: $destination"
    return
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$temporaryDirectory = Join-Path ([System.IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N'))
New-Item -Path $temporaryDirectory -ItemType Directory | Out-Null

try {
    $archivePath = Join-Path $temporaryDirectory 'Dotabata.zip'
    $clipPath = Join-Path $temporaryDirectory $clipName
    Invoke-WebRequest -Uri $sourceUrl -OutFile $archivePath -UseBasicParsing

    $archive = [System.IO.Compression.ZipFile]::OpenRead($archivePath)
    try {
        $clip = $archive.GetEntry($clipName)
        if ($null -eq $clip -or $clip.Length -eq 0) {
            throw "The author's download does not contain $clipName."
        }
        [System.IO.Compression.ZipFileExtensions]::ExtractToFile($clip, $clipPath)
    }
    finally {
        $archive.Dispose()
    }

    New-Item -Path $destinationDirectory -ItemType Directory -Force | Out-Null
    Move-Item -LiteralPath $clipPath -Destination $destination
    Write-Output "Installed gameplay BGM: $destination"
}
finally {
    foreach ($temporaryFile in @($archivePath, $clipPath)) {
        if (Test-Path -LiteralPath $temporaryFile -PathType Leaf) {
            Remove-Item -LiteralPath $temporaryFile
        }
    }
    Remove-Item -LiteralPath $temporaryDirectory
}
