param([string]$BuildRoot="$PSScriptRoot/Build/Editor",
      [string]$Engine="C:/Program Files/Epic Games/UE_4.27/Engine",
      [switch]$CustomSound,[switch]$ReuseTextures,
      [string]$LogRoot="$PSScriptRoot/Build/Packages")
$ErrorActionPreference='Stop'
$StockSound=!$CustomSound
$log=Join-Path $LogRoot (Get-Date -Format yyyyMMdd-HHmmss-fff)
New-Item -Type Directory -Force $BuildRoot,$log|Out-Null
$log=(Resolve-Path $log).Path
Write-Host $log
Get-Process FSD*,UE4*,Unreal*,CrashReport*,ShaderCompile* -ErrorAction SilentlyContinue|Select-Object Name,Id,Path|ConvertTo-Json|Set-Content "$log/process.json"
Copy-Item "$PSScriptRoot/Config","$PSScriptRoot/Source","$PSScriptRoot/FSD.uproject" $BuildRoot -Recurse -Force
function Invoke-NukeStage($name,$tool,$arguments){
    & "$Engine/$tool" @arguments *> "$log/$name.log"
    if($LASTEXITCODE){Get-Content "$log/$name.log" -Tail 15;throw $name}
}
if($CustomSound){
    ffmpeg -v error -nostdin -y -i "$PSScriptRoot/Audio/NuclearBlast.wav" -map_metadata -1 -fflags +bitexact -ac 2 -ar 48000 -c:a pcm_s16le "$BuildRoot/NuclearBlast.wav"
    if($LASTEXITCODE -or (Get-Item "$BuildRoot/NuclearBlast.wav").Length -ne (44+286482*4)){throw 'NuclearBlast PCM conversion'}
}
if(!$ReuseTextures){
    Add-Type -Path "$PSScriptRoot/Animation/Explosion.cs" -CompilerOptions '/optimize'
    [Explosion]::Bake([IO.Path]::GetFullPath($BuildRoot))
}
$p="$BuildRoot/FSD.uproject"
Invoke-NukeStage compile Build/BatchFiles/Build.bat @('FSDEditor','Win64','Development',"-Project=$p",'-WaitMutex','-NoHotReloadFromIDE')
$ed='Binaries/Win64/UE4Editor-Cmd.exe'
$opts=@($p,'-nullrhi','-unattended','-nosound','-nocrashreports')
if($StockSound){$opts+='-StockSound'}
Invoke-NukeStage author $ed ($opts+@("-run=NukeAuthor"))
Invoke-NukeStage cook $ed ($opts+@('-run=Cook','-TargetPlatform=WindowsNoEditor','-NoDefaultMaps','-NoGameAlwaysCook','-unversioned',"-CookDir=$BuildRoot/Content","-OutputDir=$log/Cooked"))
if(Select-String "$log/cook.log" -Pattern 'Failed to compile Material'){throw 'shader'}
$base="$log/Cooked/FSD/Content"
$roots=@("$base/WeaponsNTools")
if(!$StockSound){$roots+="$base/Audio"}
$files=foreach($file in Get-ChildItem $roots -Recurse -File){
 if($file.BaseName -eq "M_RA2Pulse"){continue}
 $rel=[IO.Path]::GetRelativePath($base,$file.FullName).Replace('\','/')
 '"{0}" "../../../FSD/Content/{1}"' -f $file.FullName,$rel
}
$expected=if($StockSound){22}else{26}
if($files.Count -ne $expected){throw 'assets'}
$files|Set-Content "$log/files.txt" -Encoding utf8NoBOM
$pak=if($StockSound){"$log/RA2FatBoyNuke_P.pak"}else{"$log/RA2FatBoyNuke_CustomSound_P.pak"}
$up='Binaries/Win64/UnrealPak.exe'
Invoke-NukeStage pack $up @($pak,"-Create=$log/files.txt",'-compress')
Invoke-NukeStage verify $up @($pak,'-Verify')
Invoke-NukeStage list $up @($pak,'-List')
Get-FileHash $pak
