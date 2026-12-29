$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
& "$PSScriptRoot/SyncC1.ps1"
& "$PSScriptRoot/SyncC2.ps1"
& "$PSScriptRoot/SyncC3.ps1"
& "$PSScriptRoot/SyncC4.ps1"
& "$PSScriptRoot/SyncC5.ps1"
& "$PSScriptRoot/SyncC6.ps1"
$game='D:/Steam/steamapps/common/RimWorld'
$harmony='D:/Steam/steamapps/workshop/content/294100/2009463077/1.7/Assemblies/0Harmony.dll'
$sdk='C:/Users/Major/Desktop/Colony-Mobility/local-deps/dotnet'
$refs=Get-ChildItem -LiteralPath $game -Filter '*.dll' | Where-Object Name -match '^(System\.(?!.*Native).*|netstandard|mscorlib|Assembly-CSharp|UnityStubs|Waylith|Brutal.Core.Collections)\.dll$' | ForEach-Object {"/r:$($_.FullName)"}
$out='Build/ReadyShift'
[void][IO.Directory]::CreateDirectory("$PSScriptRoot/$out/Assemblies")
& "$sdk/dotnet.exe" "$sdk/sdk/8.0.425/Roslyn/bincore/csc.dll" /noconfig /nostdlib /target:library /optimize+ /deterministic /langversion:latest /nologo "/out:$out/Assemblies/ReadyShift.dll" "/r:$harmony" @refs (Get-ChildItem Source/*.cs).FullName
if ($LASTEXITCODE -ne 0) {throw 'Compile failed'}
Copy-Item About/Preview.png "$out/About/Preview.png"


} finally { Pop-Location }
