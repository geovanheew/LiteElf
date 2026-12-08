$ErrorActionPreference = "Stop"
$root = "D:\BroserLite"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

New-Item -ItemType Directory -Force -Path "$root\bin", "$root\dist", "$root\build_tmp" | Out-Null
Copy-Item "$root\lib\*" "$root\bin\" -Force

Write-Host "[1/3] Compilando BroserLite.exe..."
& $csc /nologo /target:winexe /platform:x64 /optimize+ `
    /out:"$root\bin\BroserLite.exe" `
    /r:"System.dll" `
    /r:"System.Core.dll" `
    /r:"System.Drawing.dll" `
    /r:"System.Windows.Forms.dll" `
    /r:"System.Web.Extensions.dll" `
    /r:"$root\lib\Microsoft.Web.WebView2.Core.dll" `
    /r:"$root\lib\Microsoft.Web.WebView2.WinForms.dll" `
    "$root\src\*.cs"

& "$root\bin\BroserLite.exe" --export-icon "$root\bin\BroserLite.ico"

& $csc /nologo /target:winexe /platform:x64 /optimize+ `
    /win32icon:"$root\bin\BroserLite.ico" `
    /out:"$root\bin\BroserLite.exe" `
    /r:"System.dll" `
    /r:"System.Core.dll" `
    /r:"System.Drawing.dll" `
    /r:"System.Windows.Forms.dll" `
    /r:"System.Web.Extensions.dll" `
    /r:"$root\lib\Microsoft.Web.WebView2.Core.dll" `
    /r:"$root\lib\Microsoft.Web.WebView2.WinForms.dll" `
    "$root\src\*.cs"

Write-Host "[2/3] Compactando payload para o instalador leve..."
$payloads = @(
    "BroserLite.exe",
    "BroserLite.ico",
    "Microsoft.Web.WebView2.Core.dll",
    "Microsoft.Web.WebView2.WinForms.dll",
    "WebView2Loader.dll"
)

$resArgs = @()
foreach ($f in $payloads) {
    $inFile = "$root\bin\$f"
    $gzFile = "$root\build_tmp\$f.gz"
    $bytes = [System.IO.File]::ReadAllBytes($inFile)
    $fs = [System.IO.File]::Create($gzFile)
    $gz = New-Object System.IO.Compression.GZipStream($fs, [System.IO.Compression.CompressionLevel]::Optimal)
    $gz.Write($bytes, 0, $bytes.Length)
    $gz.Close()
    $fs.Close()
    $resArgs += "/resource:`"$gzFile`",payload.$f.gz"
}

Write-Host "[3/3] Compilando BroserLite-Setup.exe..."
$setupCmd = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/win32icon:`"$root\bin\BroserLite.ico`"",
    "/out:`"$root\dist\BroserLite-Setup.exe`"",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll"
) + $resArgs + @("$root\installer\SetupProgram.cs")

& $csc $setupCmd
Remove-Item -Recurse -Force "$root\build_tmp" -ErrorAction SilentlyContinue

Write-Host "Concluido!"
Get-Item "$root\bin\BroserLite.exe", "$root\dist\BroserLite-Setup.exe" | Select-Object FullName, @{N="SizeKB";E={[math]::Round($_.Length/1KB, 1)}}
