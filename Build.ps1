$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force release | Out-Null
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:release\ClipHarbor.exe /codepage:65001 App.cs Design.cs Updates.cs Language.cs Tools.cs
if($LASTEXITCODE){throw 'Build failed'}
(Get-FileHash release\ClipHarbor.exe).Hash | Set-Content release\ClipHarbor.exe.sha256 -Encoding ascii


