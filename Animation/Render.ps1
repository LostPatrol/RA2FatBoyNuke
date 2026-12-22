param([Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $Output){throw "Choose a new output directory"}
$out=(New-Item -ItemType Directory -Path $Output).FullName
$raw=Join-Path $out 'explosion.rgba'
Add-Type -Path "$PSScriptRoot/Explosion.cs" -CompilerOptions '/optimize'
[Explosion]::Render($raw,4,(0..77),$true,0)
if((Get-Item $raw).Length -ne (78*1280*1152*4)){throw 'Frame length mismatch'}
ffmpeg -nostdin -v error -f rawvideo -pixel_format rgba -video_size 1280x1152 -framerate 40 -i $raw -start_number 0 -threads 6 -compression_level 5 "$out/Explosion-%03d.png"
if($LASTEXITCODE -or (Get-ChildItem "$out/Explosion-*.png").Count -ne 78){throw 'Frame export failed'}
Remove-Item -LiteralPath $raw
