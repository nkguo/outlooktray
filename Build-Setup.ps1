param(
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Version = '1.0.0',
    [string]$Compiler
)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    if (!$Compiler) {
        $roots = @(
            [Environment]::GetFolderPath('LocalApplicationData') + '\Programs'
            ${env:ProgramFiles(x86)}
        )
        $paths = foreach ($root in $roots) { Join-Path $root 'Inno Setup 6\ISCC.exe' }
        $paths += Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*' |
            Where-Object { $_.DisplayName -like 'Inno Setup*' -and $_.InstallLocation } |
            ForEach-Object { Join-Path $_.InstallLocation 'ISCC.exe' }
        $Compiler = $paths | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    }
    if (!$Compiler) { throw 'Install Inno Setup 6.7 or specify -Compiler.' }

    dotnet publish .\OutlookTray.csproj -c Release -r win-x64 --no-self-contained -o bin\app `
        -p:PublishSingleFile=true -p:DebugType=None "-p:Version=$Version"
    if ($LASTEXITCODE) { throw 'dotnet publish failed' }
    & $Compiler /Qp "/DAppVersion=$Version" .\OutlookTray.iss
    if ($LASTEXITCODE) { throw 'Inno Setup compilation failed' }
    $portable = "OutlookTray-$Version-Portable-x64.exe"
    Copy-Item -LiteralPath 'bin\app\OutlookTray.exe' -Destination "bin\dist\$portable"
    foreach ($name in $portable, "OutlookTray-$Version-Setup-x64.exe") {
        $hash = (Get-FileHash "bin\dist\$name" -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $name" | Set-Content "bin\dist\$name.sha256" -Encoding ascii
        Write-Output "bin\dist\$name"
    }
}
finally { Pop-Location }
