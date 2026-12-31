# Build-only reference. Both application formats carry the signed Microsoft
# interop assembly, the x64 loader and Microsoft's distribution notice.
$ErrorActionPreference='Stop'
$version='1.0.3537.50'
$expected='5EA526BBD728ADDA0DA4D31219267E96460494A427E4894C4E09D9F320F4B9AA'
$folder=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\build\WebSdk'))
[void][IO.Directory]::CreateDirectory($folder)
$archive=Join-Path $folder 'WebView2.nupkg'
if(!(Test-Path -LiteralPath $archive)){
    $source="https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg"
    $scratch=Join-Path $folder ("WebView2-"+[guid]::NewGuid().ToString('N')+".tmp")
    $ProgressPreference='SilentlyContinue'
    try{
        Invoke-WebRequest -Uri $source -UseBasicParsing -OutFile $scratch
        if((Get-FileHash -LiteralPath $scratch -Algorithm SHA256).Hash -ne $expected){throw 'WebView2 SDK download failed hash verification.'}
        [IO.File]::Move($scratch,$archive)
    }finally{if([IO.File]::Exists($scratch)){[IO.File]::Delete($scratch)}}
}
if((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expected){throw 'Unexpected WebView2 SDK archive. Check build\WebSdk\WebView2.nupkg.'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$hashes=@{
    'Microsoft.Web.WebView2.Core.dll'='E6C517412C245C0F0D65FC494D4F7BF883EBA3CFD7023C3F66CC1FE774EC0A22'
    'WebView2Loader.dll'='2F965E10AED3B356A408978A0E6D74EB86E3E722DD008FA9AD39F68884479E85'
    'LICENSE.txt'='0AF8F1B807512AAE39C2AC1AA4D0CAE65CABECB6FD554B8439A5162A0D6ECA55'
}
$package=[IO.Compression.ZipFile]::OpenRead($archive)
try{
    foreach($path in 'lib/net462/Microsoft.Web.WebView2.Core.dll','runtimes/win-x64/native/WebView2Loader.dll','LICENSE.txt'){
        $entry=$package.GetEntry($path)
        $outPath=Join-Path $folder $entry.Name
        if(!(Test-Path -LiteralPath $outPath)){
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$outPath,$false)
        }
        if((Get-FileHash -LiteralPath $outPath -Algorithm SHA256).Hash -ne $hashes[$entry.Name]){
            throw "Unexpected WebView2 build cache entry $($entry.Name). Check build\WebSdk."
        }
        "/resource:$outPath,web.$($entry.Name)"
    }
    "/reference:$folder\Microsoft.Web.WebView2.Core.dll"
}finally{$package.Dispose()}
