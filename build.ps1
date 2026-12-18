# Builds dist\HammerheadEyeball.dll against your own copy of the game.
# Needs Nuclear Option with BepInEx 5. No .NET SDK required.
param([string]$Game = "${env:ProgramFiles(x86)}\Steam\steamapps\common\Nuclear Option")

$managed = "$Game\NuclearOption_Data\Managed"
$refs = @('mscorlib', 'netstandard', 'System', 'System.Core', 'UnityEngine', 'UnityEngine.CoreModule', 'Assembly-CSharp', 'Mirage' |
    ForEach-Object { "$managed\$_.dll" }) + "$Game\BepInEx\core\BepInEx.dll", "$Game\BepInEx\core\0Harmony.dll"

New-Item -ItemType Directory -Force "$PSScriptRoot\dist" | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /noconfig /nostdlib+ /target:library `
    "/out:$PSScriptRoot\dist\HammerheadEyeball.dll" ($refs | ForEach-Object { "/reference:$_" }) "$PSScriptRoot\src\*.cs"
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
"sha256:" + (Get-FileHash "$PSScriptRoot\dist\HammerheadEyeball.dll" -Algorithm SHA256).Hash.ToLower()
