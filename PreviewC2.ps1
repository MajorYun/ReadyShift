$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$src="$PSScriptRoot/Build/ReadyShift/Textures/ReadyShift/C2"
$page=[Drawing.Bitmap]::new(1000,470)
$g=[Drawing.Graphics]::FromImage($page)
$g.Clear([Drawing.ColorTranslator]::FromHtml('#101820'))
$g.InterpolationMode='HighQualityBicubic'
$g.TextRenderingHint='AntiAliasGridFit'
$font=[Drawing.Font]::new('Microsoft YaHei UI',12)
$accent=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#67E9EE'))
function Draw-Caption($x,$y,$s,$ink){$g.DrawString($s,$font,$ink,$x,$y)}
function Draw-File($key,$cx,$bottom,$w,$h){
 $b=[Drawing.Bitmap]::new("$src/$key.png")
 $g.DrawImage($b,[Drawing.Rectangle]::new(($cx-$w/2),($bottom-$h),$w,$h))
 $b.Dispose()
}
Draw-Caption 28 18 'RS    /    C2      军械调度      ·      运行包素材校对' $accent
$names='Rack','Blades','Armor','Crate','Station'
$labels='六位长枪柜','短兵架','护甲柜','战术补给箱','综合战备柜'
$commands='Muster','Depot','Dress','Rally','ReturnKit'
$actions='整备集结','军械库','换装','集合点','归还'
for($i=0;$i -lt 5;$i++){
 $x=100+200*$i
 $g.FillRectangle([Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#1B2732')),($x-90),63,180,202)
 Draw-File ($names[$i]+'Front') $x 213 @(168,120,166,136,140)[$i] @(122,124,104,78,140)[$i]
 Draw-Caption ($x-9*$labels[$i].Length) 225 $labels[$i] ([Drawing.Brushes]::White)
 Draw-File $commands[$i] $x 395 96 96
 Draw-Caption ($x-9*$actions[$i].Length) 408 $actions[$i] $accent
}
$font.Dispose();$accent.Dispose();$g.Dispose()
$page.Save("$PSScriptRoot/Planning/C2-Preview.png",[Drawing.Imaging.ImageFormat]::Png)
$page.Dispose()
