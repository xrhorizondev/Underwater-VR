# Original source recordings and credits are listed in UNDERWATER_AUDIO.md.
$ErrorActionPreference='Stop'
$projectRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$outputFolder=Join-Path $projectRoot 'Assets/Ocean/Resources'
$clips=@(
 @{Source='NOAA_BottlenoseDolphin.mp3';Output='HydrophoneDolphin.wav';Filter='highpass=f=250,lowpass=f=10500,loudnorm=I=-20:TP=-3:LRA=7,afade=t=in:d=0.03,afade=t=out:st=5.4:d=0.18'},
 @{Source='NOAA_Humpback.mp3';Output='HydrophoneHumpback.wav';Filter='highpass=f=25,lowpass=f=1500,loudnorm=I=-23:TP=-4:LRA=9,afade=t=in:d=0.4,afade=t=out:st=53.5:d=1'},
 @{Source='NOAA_RedGrouper.mp3';Output='HydrophoneGrouper.wav';Filter='highpass=f=70,lowpass=f=2200,loudnorm=I=-25:TP=-5:LRA=9,afade=t=in:d=0.05,afade=t=out:st=33.5:d=0.5'},
 @{Source='NOAA_OffshoreDolphin.mp3';Output='HydrophoneOffshoreDolphin.wav';Filter='highpass=f=250,lowpass=f=9000,loudnorm=I=-22:TP=-4:LRA=7,afade=t=in:d=0.05,afade=t=out:st=4.65:d=0.2'}
)
foreach($clip in $clips){
 & ffmpeg -hide_banner -loglevel error -i (Join-Path $PSScriptRoot $clip.Source) -ac 1 -ar 24000 -af $clip.Filter -c:a pcm_s16le -y (Join-Path $outputFolder $clip.Output)
 if($LASTEXITCODE -ne 0){throw "Audio processing failed: $($clip.Source)"}
}
