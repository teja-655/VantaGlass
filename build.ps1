param([switch]$Test,[switch]$Preview,[switch]$Package)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
 $compiler=Join-Path $fx 'csc.exe'
 if(!(Test-Path $compiler)){throw '64-bit Windows and .NET Framework 4.8 are required.'}
 $dest=Join-Path $PSScriptRoot 'build\2.6.0\VantaGlass'
 [void](New-Item -Path "$dest\media" -ItemType Directory -Force)
 $files='Crimson-Eclipse.png','Crimson-Eclipse-Live.mp4','Midnight-Sakura.png','Midnight-Sakura-Live.mp4','Sakura-Crossing.png'
 foreach($file in $files){Copy-Item -LiteralPath "media\$file" -Destination "$dest\media"}
 $looks='Crimson Hours.vglass','Quiet Glass.vglass','Midnight Glass.vglass'
 [void](New-Item -Path "$dest\looks" -ItemType Directory -Force)
 foreach($look in $looks){Copy-Item -LiteralPath "looks\$look" -Destination "$dest\looks"}
 $options=@('/nologo','/codepage:65001','/optimize+','/target:winexe','/platform:x64','/main:VantaGlass.Program',"/out:$dest\VantaGlass.exe",'/win32icon:src\VantaGlass.ico','/win32manifest:src\VantaGlass.manifest','/reference:System.Management.dll,System.Net.Http.dll,System.Web.Extensions.dll,System.Drawing.dll,System.Windows.Forms.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,System.Xaml.dll,System.Core.dll,System.dll,System.Xml.dll')
 foreach($assembly in 'WindowsBase','PresentationFramework','PresentationCore','UIAutomationClient','UIAutomationTypes'){
  $options+="/reference:$fx\WPF\$assembly.dll"
 }
 foreach($assembly in 'System.Runtime','System.Runtime.WindowsRuntime','System.Runtime.InteropServices.WindowsRuntime'){
  $options+="/reference:$fx\$assembly.dll"
 }
 foreach($assembly in 'Windows.Foundation','Windows.Storage','Windows.System','Windows.Media','Windows.Graphics','Windows.UI'){
  $options+="/reference:$env:windir\System32\WinMetadata\$assembly.winmd"
 }
 foreach($item in Get-ChildItem 'src\*.xaml'){$options+="/resource:$($item.FullName),$($item.Name)"}
 $options+='/resource:src\VantaGlass.ico,VantaGlass.ico'
 $options+=@(& "$PSScriptRoot\src\WebViewBuild.ps1")
 $options+=@(Get-ChildItem 'src\*.cs','tests\*.cs' |ForEach-Object {$_.FullName})
 & $compiler @options
 if($LASTEXITCODE -ne 0){throw 'Build failed.'}
 foreach($file in 'LICENSE','MEDIA.md','README.md'){if(Test-Path $file){Copy-Item -LiteralPath $file -Destination $dest}}
 $single=Join-Path $PSScriptRoot 'build\VantaGlass-2.6.0-win-x64.exe'
 $standalone=@('/nologo',"/out:$single")
 foreach($file in $files){$standalone+="/resource:media\$file,vg.media/$file"}
 foreach($look in $looks){$standalone+="/resource:looks\$look,vg.looks/$look"}
 $standalone+=@($options|Where-Object {$_ -notlike '/out:*' -and $_ -ne '/nologo'})
 & $compiler @standalone
 if($LASTEXITCODE -ne 0){throw 'Standalone build failed.'}
 $sha=(Get-FileHash -LiteralPath $single -Algorithm SHA256).Hash.ToLowerInvariant()
 [IO.File]::WriteAllText("$single.sha256",$sha+'  '+[IO.Path]::GetFileName($single)+[Environment]::NewLine,[Text.Encoding]::ASCII)
 if($Test -or $Preview -or $Package){
  & $single --self-test | Out-Host
  if($LASTEXITCODE -ne 0){throw 'Standalone self-test failed.'}
  & "$dest\VantaGlass.exe" --self-test | Out-Host
  if($LASTEXITCODE -ne 0){throw 'Self-tests failed.'}
 }
 if($Test -or $Package){
  & $single --test-controls | Out-Host
  if($LASTEXITCODE -ne 0){throw 'Interaction checks failed.'}
 }
 if($Preview){
  & "$dest\VantaGlass.exe" --screenshots | Out-Host
  if($LASTEXITCODE -ne 0){throw 'Screenshot check failed.'}
 }
 if($Package){
  $zip=Join-Path $PSScriptRoot 'build\VantaGlass-2.6.0-win-x64.zip'
  # Explicit allowlist prevents accidental inclusion of private imports and old build products.
  $bundle=@('VantaGlass.exe','LICENSE','README.md','MEDIA.md')
  foreach($file in $files){$bundle+='media/'+$file}
  foreach($look in $looks){$bundle+='looks/'+$look}
  [void](New-Item -Path "$dest\docs" -ItemType Directory -Force)
  foreach($page in 'studio','schedule','clock','island','pointers','focus','settings','dock','widgets','lock','wheel','display','playlist','stats','rules','windows','styles','setup','dashboard','dashboard-edit','finishes','native','start','album'){
   Copy-Item -LiteralPath "docs\$page.png" -Destination "$dest\docs"
   $bundle+="docs/$page.png"
  }
  foreach($guide in 'GUIDE','WINDOWS','TEST-REPORT','control-checks','COMPARISON','STYLES','DESKTOP'){
   Copy-Item -LiteralPath "docs\$guide.md" -Destination "$dest\docs"
   $bundle+="docs/$guide.md"
  }
  Add-Type -AssemblyName System.IO.Compression.FileSystem
  $stream=[IO.File]::Open($zip,[IO.FileMode]::Create)
  try {
   $archive=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
   try {
    foreach($entry in $bundle) {
     [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,(Join-Path $dest $entry),$entry,[IO.Compression.CompressionLevel]::Optimal)
    }
   } finally { $archive.Dispose() }
  } finally { $stream.Dispose() }
  $digest=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
  [IO.File]::WriteAllText("$zip.sha256",$digest+'  '+[IO.Path]::GetFileName($zip)+[Environment]::NewLine,[Text.Encoding]::ASCII)
  Write-Output "$zip $digest"
 }
 Write-Output "Built $dest\VantaGlass.exe"
} finally {Pop-Location}
