$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase,System.Drawing
$v=$PSScriptRoot
foreach($d in 'Roles','Teams','Modes','Throw','Care','Source'){[void][IO.Directory]::CreateDirectory("$v/$d")}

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

$group='Roles'
Begin-Icon Assault
Shape $white 'M12 114 V87 L64 55 L116 87 V114 L64 83Z'
Shape $cyan 'M12 70 V43 L64 11 L116 43 V70 L64 38Z'
Finish-Icon
Begin-Icon Guard
Shape $white 'M12 76 L20 51 Q22 12 65 12 Q106 12 109 52 L117 72 L96 74 V106 L71 117 V75 H58 V117 L31 105 V76Z'
Shape $cyan 'M18 54 L64 61 L110 54 L94 79 H34Z'
Shape $gold 'M52 12 H76 L72 45 H56Z'
Finish-Icon
Begin-Icon Saber
Shape $white 'M51 78 V30 L64 7 L77 30 V78Z'
Shape none 'M64 39 V77' 4
Shape $cyan 'M54 83 H74 V117 H54Z'
Shape $gold 'M25 67 L64 76 L103 67 V85 L64 94 L25 85Z'
Finish-Icon
Begin-Icon Marksman
Shape $white 'M9 44 H34 L47 52 H81 L99 35 H119 V92 H99 L81 76 H47 L34 84 H9Z'
Shape $gold 'M53 30 H75 V51 H53Z'
Shape $cyan 'M19 44 H33 V84 H19Z M100 35 H118 V92 H100Z'
Shape none 'M64 76 V96 M47 97 H81' 10
Finish-Icon
Begin-Icon Grenadier
Ring 93 28 17 $gold 7
Shape $white 'M39 44 V15 H73 L91 51 H62Z'
Shape $cyan 'M26 44 H82 L99 72 L89 103 L69 117 H37 L14 95 L11 68Z'
Shape none 'M14 69 H96 M21 93 H91 M43 45 L39 72 L46 115 M66 45 L71 72 L65 115' 6
Finish-Icon
Begin-Icon Medic
Shape $white 'M45 9 H83 V45 H119 V83 H83 V119 H45 V83 H9 V45 H45Z'
Shape none 'M22 64 H47 L56 48 L70 82 L80 64 H106' 9 $ink
Shape none 'M22 64 H47 L56 48 L70 82 L80 64 H106' 4 $cyan
Finish-Icon
Begin-Icon Worker
Shape $gold 'M16 84 V67 Q16 20 64 20 Q112 20 112 67 V84Z'
Shape $white 'M50 15 H78 L72 65 H56Z M8 79 H120 V100 L64 110 L8 100Z'
Shape none 'M29 47 L37 65 M99 47 L91 65' 6
Finish-Icon
Begin-Icon Coach
Ring 22 83 12 $gold
Shape $cyan 'M26 59 L97 17 L119 39 L76 76 Q79 116 42 116 Q4 109 26 59Z'
Ring 49 83 16 $white
Shape $gold 'M57 41 L77 29 L90 44 L69 57Z' 5
Finish-Icon
$group='Teams'
function Crest($col){
 Shape $white 'M10 11 H118 V65 Q118 94 64 120 Q10 94 10 65Z'
 Shape $col 'M22 23 H106 V65 Q106 85 64 107 Q22 85 22 65Z' 4
}
Begin-Icon Alpha
Crest $cyan
Shape $ink 'M36 71 L64 34 L92 71 L64 60Z M54 74 H74 L64 89Z' 3
Finish-Icon
Begin-Icon Bravo
Crest $gold
Shape $ink 'M33 38 H47 V54 H57 V38 H71 V54 H81 V38 H95 V68 L64 88 L33 68Z' 2
Finish-Icon
Begin-Icon Charlie
Crest $red
Shape $ink 'M65 31 L76 53 L72 60 L87 51 Q99 76 65 92 Q31 80 40 51 L50 62Z' 2
Shape $gold 'M64 65 L74 79 L64 85 L54 78Z' 1
Finish-Icon
Begin-Icon Delta
Crest '#ADB4FF'
Shape $ink 'M64 28 L74 50 L100 58 L74 67 L64 94 L54 67 L28 58 L54 50Z' 2
Ring 64 58 7 $white 2
Finish-Icon
Begin-Icon Echo
Crest '#6FE6AE'
Shape $white 'M53 31 H75 V49 H93 V70 H75 V88 H53 V70 H35 V49 H53Z' 5
Finish-Icon
$group='Modes'
Begin-Icon Auto
Shape none 'M12 46 V12 H46 M82 12 H116 V46 M116 82 V116 H82 M46 116 H12 V82' 15
Shape none 'M12 46 V12 H46 M82 12 H116 V46 M116 82 V116 H82 M46 116 H12 V82' 6 $white
Shape $cyan 'M64 12 L80 49 L114 64 L80 79 L64 116 L48 79 L14 64 L48 49Z'
Ring 64 64 10 $gold 4
Finish-Icon
Begin-Icon Shield
Shape $cyan 'M15 29 L64 8 L113 29 V64 Q108 99 64 120 Q20 99 15 64Z'
Shape $white 'M64 9 L113 29 V64 Q108 99 64 120Z'
Ring 64 61 18 $gold
Finish-Icon
Begin-Icon Far
Shape $white 'M10 90 L65 35 L52 22 L118 10 L106 76 L93 63 L38 118 L35 93Z'
Shape $cyan 'M11 61 L45 27 L51 42 L25 68Z M61 117 L90 88 L104 95 L78 117Z' 4
Finish-Icon
Begin-Icon Near
Band 'M20 108 L48 80' $gold 12
Shape $cyan 'M35 73 L96 12 L118 10 L116 32 L55 93Z'
Shape $white 'M13 63 L26 50 L78 102 L65 115Z'
Finish-Icon
Begin-Icon Hold
Shape $white 'M10 58 H118 V112 H10Z'
Shape none 'M10 84 H118 M64 58 V84 M36 84 V112 M92 84 V112' 6
Shape $gold 'M52 9 H76 V30 H97 L64 63 L31 30 H52Z'
Finish-Icon
Begin-Icon Manual
Shape $white 'M12 69 Q18 57 32 65 L42 74 V20 Q52 2 63 20 V47 Q74 32 84 48 Q96 41 101 55 Q119 53 115 76 L102 113 H46Z'
Shape none 'M63 44 V65 M84 46 V67 M101 55 V72' 5
Shape $cyan 'M44 98 H108 L102 118 H49Z'
Finish-Icon
Begin-Icon Twin
Shape $cyan 'M34 7 L48 29 V79 H20 V29Z'
Shape $white 'M94 7 L108 29 V79 H80 V29Z'
Shape $white 'M25 85 H43 V117 H25Z M85 85 H103 V117 H85Z'
Shape $gold 'M10 74 H58 V90 H10Z M70 74 H118 V90 H70Z'
Finish-Icon
$group='Throw'
function Flight{
 Ring 24 85 15 $white
 Band 'M21 49 Q55 4 101 39' $cyan 8
 Shape $cyan 'M91 11 L119 56 L69 51Z' 5
}
Begin-Icon Permit
Flight
Band 'M54 88 L74 107 L111 70' $gold 12
Finish-Icon
Begin-Icon Deny
Flight
Band 'M28 17 L105 109' $red 16
Finish-Icon
Begin-Icon Smoke
Shape $white 'M34 106 C0 108 0 66 24 60 C12 37 34 24 48 31 C62 3 103 17 98 48 C128 46 128 87 105 90 Q99 107 77 106Z'
Shape none 'M25 61 Q50 54 51 73 M98 48 Q77 50 79 66' 6
Shape none 'M36 89 Q49 77 64 88 T94 85' 8 $ink
Finish-Icon
Begin-Icon Emp
Shape $cyan 'M27 25 Q-9 64 27 103 L39 90 Q16 64 39 38Z M101 25 Q137 64 101 103 L89 90 Q112 64 89 38Z'
Shape $gold 'M64 9 H88 L68 52 H90 L46 119 L56 72 H36Z'
Finish-Icon
Begin-Icon Frag
Shape $white 'M9 22 L44 31 L29 51Z M78 12 L113 10 L92 44Z M86 89 L117 80 L107 113Z M12 101 L39 79 L45 114Z'
Shape $gold 'M59 15 L74 48 L112 56 L76 73 L64 111 L48 74 L14 66 L50 50Z'
Finish-Icon
Begin-Icon Fire
Shape $red 'M52 8 Q86 19 84 60 L104 37 C141 136 7 146 19 70 L38 40 Q36 62 49 67 Q68 41 52 8Z'
Shape $gold 'M63 56 Q64 77 43 86 Q40 111 66 115 Q96 103 79 77 L73 87Z' 4
Finish-Icon
$group='Care'
Begin-Icon Mend
Band 'M24 106 L78 52' $cyan 16
Shape $white 'M26 30 L49 10 L79 17 L117 55 L94 78 L55 39Z'
Shape $gold 'M78 65 L102 40 L119 57 L94 82Z'
Finish-Icon
Begin-Icon Oil
Shape $cyan 'M64 8 C57 23 20 60 20 79 A44 40 0 0 0 108 79 C108 59 72 24 64 8Z'
Shape none 'M38 76 Q37 94 56 99' 9 $white
Finish-Icon
function Drop{
 Shape $white 'M46 9 C39 23 10 53 10 73 A36 35 0 0 0 82 73 C82 54 51 21 46 9Z'
}
Begin-Icon Buff
Drop
Band 'M46 81 L70 104 L113 52' $cyan 15
Finish-Icon
Begin-Icon Expired
Drop
Ring 85 81 34 $gold 7
Shape none 'M85 60 V83 L101 91' 9
Finish-Icon
$font=[Drawing.Font]::new('Microsoft YaHei',12)
$small=[Drawing.Font]::new('Consolas',11)
$bg=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(35,48,60))
$csv=Import-Csv "$v/../../../Planning/Art.csv"
$groups=[ordered]@{Roles='职业';Teams='队徽';Modes='战斗模式';Throw='投掷';Care='维保'}
$board=[Drawing.Bitmap]::new(1200,1300)
$g=[Drawing.Graphics]::FromImage($board)
$g.Clear([Drawing.Color]::FromArgb(14,21,28))
$g.InterpolationMode='HighQualityBicubic'
$g.PixelOffsetMode='HighQuality'
$y=12
foreach($key in $groups.Keys){
 $title=$groups[$key]
 $g.DrawString($title,$font,[Drawing.Brushes]::LightSteelBlue,18,($y+32))
 $i=0
 foreach($r in $csv){
  if($r.分类 -ne $title){continue}
  $x=173+132*$i
  $im=[Drawing.Bitmap]::new("$v/$key/$($r.资源ID).png")
  $g.FillRectangle($bg,($x-57),$y,114,114)
  $g.DrawImage($im,[Drawing.Rectangle]::new(($x-50),($y+7),100,100))
  $g.DrawString($r.名称,$font,[Drawing.Brushes]::White,($x-$g.MeasureString($r.名称,$font).Width/2),($y+120))
  $g.DrawImage($im,[Drawing.Rectangle]::new(($x-24),($y+150),48,48))
  $g.DrawImage($im,[Drawing.Rectangle]::new(($x-16),($y+207),32,32))
  $i++;$im.Dispose()
 }
 $g.DrawString('48 px',$small,[Drawing.Brushes]::LightSteelBlue,14,($y+166))
 $g.DrawString('32 px',$small,[Drawing.Brushes]::LightSteelBlue,14,($y+215))
 $y+=258
}
$g.Dispose()
$board.Save("$v/Tactical.png",[Drawing.Imaging.ImageFormat]::Png)
$board.Dispose()
$font.Dispose();$bg.Dispose();$small.Dispose()

