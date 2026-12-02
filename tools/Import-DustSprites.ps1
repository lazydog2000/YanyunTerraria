param([string]$ModSource,[string]$ArtSource)
$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
if(!$ModSource){$ModSource=Join-Path $project 'src/DrunkenTwinForms'}
if(!$ArtSource){$ArtSource=Join-Path $project 'art/dust'}
Add-Type -AssemblyName System.Drawing
$hex='2F1731','550F30','891936','AE2443','CF4958','E76C74','F99990','F5BEA8','FFE9BD','FFF4DA','775136','AC722E','DA983A','F4BE49','FFDD6D','194947','215C54','347866','409A81','65B899','91D3AC','B2ECD4','D8FAE8','F2FFF6'
$palette=@($hex | ForEach-Object {[Drawing.ColorTranslator]::FromHtml('#'+$_)})
function Import-One($imageName,$relative,$limit,$cropStart=0.0) {
 $inputPath=Join-Path $ArtSource $imageName
 $im=[Drawing.Bitmap]::FromFile($inputPath)
 try {
  $x0=$im.Width; $y0=$im.Height; $x1=0; $y1=0
  for($y=0;$y -lt $im.Height;$y+=5){ for($x=0;$x -lt $im.Width;$x+=5){
   if($im.GetPixel($x,$y).A -lt 170){continue}
   $x0=[math]::Min($x0,$x);$x1=[math]::Max($x1,$x);$y0=[math]::Min($y0,$y);$y1=[math]::Max($y1,$y)
  }}
  $x0=[int]($x0+($x1-$x0)*$cropStart)
  if($cropStart -gt 0){
   $y0=$im.Height;$y1=0
   for($y=0;$y -lt $im.Height;$y+=5){for($x=$x0;$x -le $x1;$x+=6){if($im.GetPixel($x,$y).A -ge 170){$y0=[math]::Min($y0,$y);$y1=[math]::Max($y1,$y);break}}}
  }
  $width=$x1-$x0+1;$height=$y1-$y0+1
  $scale=$limit/[math]::Max($width,$height)
  $w=[int][math]::Max(1,[math]::Round($width*$scale));$h=[int][math]::Max(1,[math]::Round($height*$scale))
  $sprite=[Drawing.Bitmap]::new(2*($w+2),2*($h+2))
  try{
   for($j=0;$j -lt $h;$j++){for($i=0;$i -lt $w;$i++){
    $s=$im.GetPixel([int]($x0+($i+.5)*$width/$w),[int]($y0+($j+.5)*$height/$h))
    if($s.A -lt 128){continue}
    $best=$palette[0];$distance=[double]::MaxValue
    foreach($p in $palette){$red=[int]$s.R-$p.R;$green=[int]$s.G-$p.G;$blue=[int]$s.B-$p.B
     $d=$red*$red*2+$green*$green*3+$blue*$blue
     if($d -lt $distance){$distance=$d;$best=$p}
    }
    for($yy=0;$yy -lt 2;$yy++){for($xx=0;$xx -lt 2;$xx++){$sprite.SetPixel(($i+1)*2+$xx,($j+1)*2+$yy,$best)}}
   }}
   $out=Join-Path $ModSource $relative
   $sprite.Save($out,[Drawing.Imaging.ImageFormat]::Png)
   Write-Output "$relative $($sprite.Width)x$($sprite.Height)"
  }finally{$sprite.Dispose()}
 }finally{$im.Dispose()}
}
Import-One 'canopy.png' 'Assets/DustCanopy.png' 22
Import-One 'rope-final.png' 'Content/Items/CloudRopeDart.png' 26
Import-One 'rope-final.png' 'Assets/DustDart.png' 14 .50

function Import-PixelSprite($imagePath, $relative) {
 $art = [Drawing.Bitmap]::FromFile($imagePath)
 try {
  $sprite = [Drawing.Bitmap]::new($art.Width * 2, $art.Height * 2)
  try {
   for ($y = 0; $y -lt $sprite.Height; $y++) {
    for ($x = 0; $x -lt $sprite.Width; $x++) {
     $sprite.SetPixel($x, $y, $art.GetPixel(($x -shr 1), ($y -shr 1)))
    }
   }
   $sprite.Save((Join-Path $ModSource $relative), [Drawing.Imaging.ImageFormat]::Png)
   Write-Output "$relative $($sprite.Width)x$($sprite.Height)"
  } finally { $sprite.Dispose() }
 } finally { $art.Dispose() }
}

Import-PixelSprite (Join-Path $ArtSource 'umbrella.png') 'Content/Items/SpringUmbrella.png'
Import-PixelSprite (Join-Path $ArtSource 'umbrella-flight.png') 'Assets/DustUmbrellaFlight.png'
Import-PixelSprite (Join-Path $ArtSource 'paper-canopy.png') 'Assets/DustPaperCanopy.png'
Import-PixelSprite (Join-Path $project 'art/lin/lin-fan.png') 'Content/Items/LinFan.png'
Import-PixelSprite (Join-Path $project 'art/lin/lin-umbrella.png') 'Content/Items/LinUmbrella.png'
Import-PixelSprite (Join-Path $project 'art/lin/lin-umbrella-hover.png') 'Assets/LinUmbrellaHover.png'
Import-PixelSprite (Join-Path $project 'art/yu/yu-umbrella.png') 'Content/Items/YuUmbrella.png'
Import-PixelSprite (Join-Path $project 'art/yu/yu-umbrella-hover.png') 'Assets/YuUmbrellaHover.png'
