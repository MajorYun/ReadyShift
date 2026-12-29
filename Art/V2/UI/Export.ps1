$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase,System.Drawing
$v=$PSScriptRoot
foreach($d in 'Commands','Status','Source'){[void][IO.Directory]::CreateDirectory("$v/$d")}
Copy-Item "$v/../../V1/Textures/Overview.png" "$v/Commands/Overview.png" -Force
$ink='#040A18';$white='#FFFAEB';$cyan='#00EAF0';$gold='#FFCA19';$red='#FF815F'
function Begin-Icon($id){
 $script:id=$id
 $script:visual=[Windows.Media.DrawingVisual]::new()
 $script:dc=$visual.RenderOpen()
 $script:svg='<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" stroke-linejoin="round" stroke-linecap="round">'
}
function Shape($color,$path,$width=6,$edge=$ink){
 $pen=[Windows.Media.Pen]::new([Windows.Media.BrushConverter]::new().ConvertFromString($edge),$width)
 $pen.LineJoin='Round';$pen.StartLineCap='Round';$pen.EndLineCap='Round'
 $fill=if($color -ne 'none'){[Windows.Media.BrushConverter]::new().ConvertFromString($color)}
 $dc.DrawGeometry($fill,$pen,[Windows.Media.Geometry]::Parse($path))
 $script:svg+="<path fill='$color' stroke='$edge' stroke-width='$width' d='$path'/>"
}
function Ring($x,$y,$r,$color,$width=6){
 Shape $color "M$($x-$r) $y A$r $r 0 1 1 $($x+$r) $y A$r $r 0 1 1 $($x-$r) $y Z" $width
}
function Band($p,$color,$w){
 Shape none $p ($w+12)
 Shape none $p $w $color
}
function Finish-Icon{
 $dc.Close()
 $bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new(128,128,96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $bmp.Render($visual)
 $enc=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
 $file=[IO.File]::Create("$v/$group/$id.png")
 try{$enc.Save($file)}finally{$file.Dispose()}
 ($svg+'</svg>') | Set-Content "$v/Source/$id.svg" -Encoding utf8NoBOM
}
$group='Commands'
Begin-Icon Link
Band 'M49 56 L83 22 A17 17 0 0 1 107 46 L77 76 Q65 88 52 78' $cyan 15
Band 'M79 72 L45 106 A17 17 0 0 1 21 82 L51 52 Q63 40 76 50' $white 15
Band 'M48 80 L80 48' $gold 9
Finish-Icon
Begin-Icon Muster
Shape $white 'M9 116 L24 96 H59 L74 116 Z'
Shape $white 'M27 103 V16 H41 V103 Z'
Shape $cyan 'M41 19 C71 4 84 39 119 21 L104 51 L119 74 C84 92 71 57 41 73 Z'
Shape $gold 'M58 32 L84 49 L58 61 L65 47 Z' 4
Ring 34 15 9 $gold 5
Finish-Icon
Begin-Icon Depot
Shape $white 'M11 113 V26 H26 V93 H102 V26 H117 V113 Z'
Shape $cyan 'M28 95 V73 L36 55 V33 H40 V10 H50 V33 H56 V68 L47 76 V95 Z'
Shape $cyan 'M72 95 V73 L80 55 V33 H84 V10 H94 V33 H100 V68 L91 76 V95 Z'
Shape $white 'M10 48 H118 V62 H10 Z'
Shape $gold 'M10 92 H118 V115 H10 Z'
Shape none 'M51 103 H77' 6
Finish-Icon
Begin-Icon Train
Ring 64 64 54 $white
Ring 64 64 36 $cyan
Ring 64 64 17 $gold
Shape none 'M64 7 V34 M64 94 V121 M7 64 H34 M94 64 H121' 7
Finish-Icon
Begin-Icon Service
Shape $white 'M11 95 L61 49 Q52 6 96 9 L78 29 L82 44 L98 49 L118 29 Q125 72 79 68 L35 118 Q7 125 11 95 Z'
Shape $cyan 'M35 86 L59 64 L67 72 L45 97 Z' 4
Ring 27 102 8 $gold 4
Finish-Icon
$group='Status'
Begin-Icon Ready
Shape $cyan 'M7 67 L25 48 L49 72 L103 15 L122 34 L49 111 Z' 8
Finish-Icon
Begin-Icon Missing
Shape $gold 'M14 15 H53 V54 H113 V109 H14 Z' 8
Shape none 'M78 17 H109 V31' 10 $white
Finish-Icon
Begin-Icon Reserved
Band 'M34 61 V48 A30 30 0 0 1 94 48 V61' $white 14
Shape $gold 'M18 54 H110 V115 H18 Z' 8
Ring 64 79 10 $ink
Shape none 'M64 80 V98' 12
Finish-Icon
Begin-Icon Busy
Ring 64 64 54 $white 8
Ring 64 64 39 $cyan 5
Shape none 'M64 38 V66 L85 79' 12
Finish-Icon
Begin-Icon Unreachable
Band 'M16 90 H37 L47 79 M81 46 L92 35 H112' $white 14
Ring 18 90 12 $white 6
Ring 110 35 12 $white 6
Band 'M26 20 L102 108' $red 17
Finish-Icon
foreach($d in 'Actions','Courses'){[void][IO.Directory]::CreateDirectory("$v/$d")}
$group='Actions'
Begin-Icon Dress
Shape $white 'M9 36 L42 12 Q62 39 83 12 L119 36 L103 62 L90 54 V111 H37 V54 L24 62 Z'
Shape $cyan 'M44 15 Q64 47 83 15 L71 58 H57 Z' 4
Shape $gold 'M24 78 H80 V64 L114 89 L80 115 V100 H24 Z'
Finish-Icon
Begin-Icon ReturnKit
Shape $white 'M10 70 H33 V95 H94 V70 H118 V116 H10 Z'
Shape $cyan 'M19 34 L51 7 V23 H75 Q103 23 103 51 V57 H82 V52 Q82 44 72 44 H51 V60 Z'
Shape $gold 'M45 65 H82 V94 H45 Z' 5
Finish-Icon
Begin-Icon Rally
Shape $white 'M7 106 L39 91 H89 L121 106 L88 119 H38 Z'
Shape $cyan 'M64 107 Q26 65 26 46 A38 38 0 1 1 102 46 Q102 65 64 107 Z'
Ring 64 46 16 $gold
Finish-Icon
$group='Courses'
Begin-Icon Aim
Ring 64 64 43 $cyan
Ring 64 64 28 $ink 3
Band 'M64 15 V39 M64 89 V113 M15 64 H39 M89 64 H113' $white 8
Ring 64 64 9 $gold 3
Finish-Icon
Begin-Icon Fist
Shape $white 'M16 59 V30 Q16 16 38 20 Q46 5 63 15 Q77 7 88 21 Q111 17 111 35 V70 L94 95 H36 Z'
Shape none 'M39 21 V46 M63 15 V46 M87 21 V46' 5
Shape $cyan 'M15 64 Q11 46 29 46 H70 Q80 66 53 68 L49 85 H29 Z'
Shape $gold 'M30 88 H99 V116 H30 Z'
Shape none 'M73 102 H84' 5
Finish-Icon
Begin-Icon Lift
Shape $white 'M10 53 H118 V75 H10 Z'
Shape $cyan 'M23 24 H45 V104 H23 Z M83 24 H105 V104 H83 Z'
Shape $gold 'M7 39 H23 V89 H7 Z M105 39 H121 V89 H105 Z'
Finish-Icon
Begin-Icon Rest
Shape $white 'M87 13 A54 54 0 1 0 116 83 A45 45 0 0 1 87 13 Z'
Shape $gold 'M87 27 L94 44 L112 50 L94 56 L87 73 L80 56 L63 50 L80 44 Z' 4
Finish-Icon
Begin-Icon Duel
Band 'M24 105 L50 79 M104 105 L78 79' $white 11
Band 'M83 84 L22 23' '#378FFF' 19
Band 'M45 84 L106 23' '#FF8B25' 19
Shape none 'M26 68 L59 101 M69 101 L102 68' 8
Finish-Icon
Begin-Icon Watch
Shape $white 'M6 64 Q64 -17 122 64 Q64 145 6 64 Z'
Ring 64 64 31 $cyan
Ring 64 64 13 $ink
Ring 74 54 7 $white 0
Finish-Icon
$board=[Drawing.Bitmap]::new(1110,772)
$g=[Drawing.Graphics]::FromImage($board)
$g.Clear([Drawing.Color]::FromArgb(14,21,28))
$g.InterpolationMode='HighQualityBicubic'
$g.PixelOffsetMode='HighQuality'
$font=[Drawing.Font]::new('Microsoft YaHei',13)
$small=[Drawing.Font]::new('Consolas',11)
$bg=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(35,48,60))
function Row($folder,$title,$top,$names,$labels,$sizes){
 $g.DrawString($title,$font,[Drawing.Brushes]::LightSteelBlue,24,$top)
 for($i=0;$i -lt $names.Length;$i++){
  $x=155+$i*168
  $im=[Drawing.Bitmap]::new("$v/$folder/$($names[$i]).png")
  $g.FillRectangle($bg,($x-74),($top+47),148,148)
  $g.DrawImage($im,[Drawing.Rectangle]::new(($x-64),($top+57),128,128))
  $word=$labels[$i]
  $g.DrawString($word,$font,[Drawing.Brushes]::White,($x-$g.MeasureString($word,$font).Width/2),($top+202))
  $y=$top+269
  foreach($size in $sizes){
   if(!$i){$g.DrawString("$size px",$small,[Drawing.Brushes]::LightSteelBlue,18,($y-9))}
   $g.FillRectangle($bg,($x-$size/2-4),($y-$size/2-4),($size+8),($size+8))
   $g.DrawImage($im,[Drawing.Rectangle]::new(($x-$size/2),($y-$size/2),$size,$size))
   $y+=62
  }
  $im.Dispose()
 }
}
Row Commands '01    战术沙盘    /    指令' 18 ('Overview','Link','Muster','Depot','Train','Service') ('战备总览','设施连接','整备集结','军械库','训练计划','维修保养') (48,32)
Row Status '02    共用状态    /    标记' 388 ('Ready','Missing','Reserved','Busy','Unreachable') ('就绪','缺件','已预留','占用','不可达') (32,20)
$g.Dispose()
$board.Save("$v/Review.png",[Drawing.Imaging.ImageFormat]::Png)
$board.Dispose()
$board=[Drawing.Bitmap]::new(1110,772)
$g=[Drawing.Graphics]::FromImage($board)
$g.Clear([Drawing.Color]::FromArgb(14,21,28))
$g.InterpolationMode='HighQualityBicubic'
$g.PixelOffsetMode='HighQuality'
Row Courses '03    训练区    /    课程' 18 ('Aim','Fist','Lift','Rest','Duel','Watch') ('射击','格斗','体能','休整','双人对练','观战') (48,32)
Row Actions '04    个人    /    动作' 388 ('Dress','ReturnKit','Rally') ('换装','归还集装','集合点') (48,32)
$g.Dispose()
$board.Save("$v/Training.png",[Drawing.Imaging.ImageFormat]::Png)
$board.Dispose()
$font.Dispose();$bg.Dispose();$small.Dispose()



