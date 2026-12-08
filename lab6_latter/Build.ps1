param([switch]$Verify, [string]$VerificationDirectory = (Join-Path ([IO.Path]::GetTempPath()) ('Lab6-check-' + [guid]::NewGuid().ToString('N'))))
$ErrorActionPreference = 'Stop'
# Use a supported SDK. A per-user dotnet installation is also supported.
$localDotnet = Join-Path $env:USERPROFILE '.dotnet\dotnet.exe'
$dotnet = if (Test-Path -LiteralPath $localDotnet) { $localDotnet } else { (Get-Command dotnet).Source }
$project = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.csproj' | Select-Object -First 1
$artifactDirectory = Join-Path ([IO.Path]::GetTempPath()) ('Lab6-build-' + [guid]::NewGuid().ToString('N'))
$publishDirectory = Join-Path $artifactDirectory 'publish'
& $dotnet publish $project.FullName -c Release -r win-x64 --self-contained true --artifacts-path $artifactDirectory -o $publishDirectory
if ($LASTEXITCODE -ne 0) { throw 'Сборка не выполнена.' }
$releaseDirectory = Join-Path $PSScriptRoot 'release'
New-Item -ItemType Directory -Path $releaseDirectory -Force | Out-Null
$executableName = $project.BaseName + '.exe'
Copy-Item -LiteralPath (Join-Path $publishDirectory $executableName) -Destination (Join-Path $releaseDirectory $executableName) -Force
Write-Host ('Готово: ' + (Join-Path $releaseDirectory $executableName))
if ($Verify) {
    $process = Start-Process -FilePath (Join-Path $releaseDirectory $executableName) -ArgumentList @('--verify',('"' + $VerificationDirectory + '"')) -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw ('Ошибка проверки: ' + $VerificationDirectory) }
    Write-Host ('Результаты проверок: ' + $VerificationDirectory)
}
