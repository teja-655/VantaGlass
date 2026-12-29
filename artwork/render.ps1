param(
    [ValidateSet('All','Crimson-Eclipse','Midnight-Sakura')]
    [string]$Scene = 'All',
    [switch]$Encode
)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $compiler)) { throw 'Install .NET Framework 4.8 on x64 Windows.' }
    $run = Join-Path 'build\rendered' (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
    $output = (New-Item -Path $run -ItemType Directory).FullName
    $exe = Join-Path $output 'Renderer.exe'
    $sources = 'artwork\Renderer.cs','artwork\Eclipse.cs','artwork\Sakura.cs','artwork\NightEncoder.cs'
    & $compiler /nologo /codepage:65001 /optimize+ /platform:x64 /reference:System.Drawing.dll "/out:$exe" @sources
    if ($LASTEXITCODE -ne 0) { throw 'The animation tool could not be built.' }
    $mode = if ($Encode) { 'encode' } else { 'preview' }
    & $exe $Scene.ToLowerInvariant() $mode $output
    if ($LASTEXITCODE -ne 0) { throw 'Animation rendering failed. See the error above.' }
    Write-Output "Rendered to $output"
} finally {
    Pop-Location
}
