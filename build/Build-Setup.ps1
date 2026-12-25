param(
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Version = '1.0.0',
    [string]$Compiler
)

$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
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

    $publish = Join-Path $PWD 'src\OutlookTray\bin\Release\net10.0-windows\win-x64\publish'
    dotnet publish .\src\OutlookTray\OutlookTray.csproj -c Release -r win-x64 --no-self-contained `
        -p:PublishSingleFile=true -p:DebugType=None "-p:Version=$Version"
    if ($LASTEXITCODE) { throw 'dotnet publish failed' }
    & $Compiler /Qp "/DAppVersion=$Version" "/DPublishDir=$publish" .\installer\OutlookTray.iss
    if ($LASTEXITCODE) { throw 'Inno Setup compilation failed' }
    foreach ($name in 'OutlookTray.exe', "OutlookTray-$Version-Setup-x64.exe") {
        $hash = (Get-FileHash "$publish\$name" -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $name" | Set-Content "$publish\$name.sha256" -Encoding ascii
        Write-Output "$publish\$name"
    }
}
finally { Pop-Location }
