$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force release | Out-Null
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /win32icon:ClipHarbor.ico /nologo /target:winexe /out:release\ClipHarbor.exe /codepage:65001 App.cs Design.cs Updates.cs Language.cs Tools.cs Bitrate.cs Sensors.cs Metadata.cs /reference:System.Management.dll
if($LASTEXITCODE){throw 'Build failed'}
if($env:CLIPHARBOR_CERT){
 $cert=Get-Item -LiteralPath ("Cert:\CurrentUser\My\"+$env:CLIPHARBOR_CERT)
 $sig=Set-AuthenticodeSignature -FilePath release\ClipHarbor.exe -Certificate $cert -HashAlgorithm SHA256 -TimestampServer 'http://timestamp.digicert.com'
 if($sig.Status -ne 'Valid' -or !$sig.TimeStamperCertificate){throw 'Signing failed'}
}
(Get-FileHash release\ClipHarbor.exe).Hash | Set-Content release\ClipHarbor.exe.sha256 -Encoding ascii





