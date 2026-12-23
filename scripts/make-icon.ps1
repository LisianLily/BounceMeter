$ErrorActionPreference='Stop'
Set-Location (Join-Path $PSScriptRoot "../assets/icon")
Add-Type -AssemblyName System.Drawing
# Use only the original 400 px artwork. Extend its existing surface and
# two-pixel rim into the old transparent corners, leaving the body untouched.
$original=[Drawing.Bitmap]::FromFile("$pwd\IconOriginal.png")
$base=$original.Clone()
$radius=32
$white=[Drawing.Color]::White

for($y=0;$y -lt 400;$y++){
    $v=[Math]::Min($y,399-$y)
    if($v -gt 135){continue}
    for($x=0;$x -lt 400;$x++){
        $u=[Math]::Min($x,399-$x)
        if($u -gt 135){continue}
        # Test just outside the old contour to include its antialiased rim.
        $ox=if($x -lt 200){[Math]::Max(0,$x-3)}else{[Math]::Min(399,$x+3)}
        $oy=if($y -lt 200){[Math]::Max(0,$y-3)}else{[Math]::Min(399,$y+3)}
        $weight=1.0
        if($original.GetPixel($ox,$oy).A -eq 255){
            if($y -lt 338 -or $u -gt 75){continue}
            # Fade the old corner highlight into the matching flat stripe.
            for($k=4;$k -le 20;$k++){
                $xx=if($x -lt 200){[Math]::Max(0,$x-$k)}else{[Math]::Min(399,$x+$k)}
                if($original.GetPixel($xx,[Math]::Min(399,$y+$k)).A -lt 255){break}
            }
            $weight=[Math]::Min((21-$k)/10.0,[Math]::Min(1.0,(76-$u)/6.0))
            if($weight -le 0){continue}
        }
        $dx=[Math]::Max(0.0,$radius-$u-0.5)
        $dy=[Math]::Max(0.0,$radius-$v-0.5)
        $depth=$radius-[Math]::Sqrt($dx*$dx+$dy*$dy)
        $alpha=[int](255*[Math]::Min(1.0,[Math]::Max(0.0,$depth+0.5)))
        $fill=$white
        if($y -ge 338){
            # Repeat the matching row of the center stripe, including its bevel.
            $tx=if($x -lt 200){$x+160}else{$x-160}
            if($u -lt 68){$tx=200}
            $fill=$original.GetPixel($tx,$y)
        }
        $mix=[Math]::Min(1.0,[Math]::Max(0.0,$depth-1.5))
        $r=[int](224+($fill.R-224)*$mix)
        $g=[int](224+($fill.G-224)*$mix)
        $b=[int](224+($fill.B-224)*$mix)
        if($alpha -eq 0){$r=$g=$b=0}
        if($weight -lt 1){
            $old=$original.GetPixel($x,$y)
            $r=[int]($old.R+($r-$old.R)*$weight)
            $g=[int]($old.G+($g-$old.G)*$weight)
            $b=[int]($old.B+($b-$old.B)*$weight)
        }
        $base.SetPixel($x,$y,[Drawing.Color]::FromArgb($alpha,$r,$g,$b))
    }
}
$base.Save("$pwd\BounceMeter.png",[Drawing.Imaging.ImageFormat]::Png)
$sizes=16,20,24,32,40,48,64,96,128,256
$out=[IO.BinaryWriter]::new([IO.File]::Create("$pwd\BounceMeter.ico"))
$out.Write([uint16]0); $out.Write([uint16]1); $out.Write([uint16]$sizes.Count)
$offset=6+16*$sizes.Count
$payload=[IO.MemoryStream]::new()
foreach($n in $sizes){
    $bmp=[Drawing.Bitmap]::new($n,$n)
    $g=[Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode='HighQualityBicubic'
    $g.PixelOffsetMode='Half'
    $attr=[Drawing.Imaging.ImageAttributes]::new()
    $attr.SetWrapMode([Drawing.Drawing2D.WrapMode]::TileFlipXY)
    $g.DrawImage($base,[Drawing.Rectangle]::new(0,0,$n,$n),0,0,400,400,[Drawing.GraphicsUnit]::Pixel,$attr)
    $attr.Dispose()
    $g.Dispose()
    $stream=[IO.MemoryStream]::new()
    $bmp.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
    $out.Write([byte]($n%256));$out.Write([byte]($n%256));$out.Write([uint16]0)
    $out.Write([uint16]1);$out.Write([uint16]32)
    $out.Write([uint32]$stream.Length);$out.Write([uint32]$offset)
    $offset+=$stream.Length
    $stream.WriteTo($payload)
    $stream.Dispose();$bmp.Dispose()
}
$out.Write($payload.ToArray())
$out.Dispose();$payload.Dispose();$base.Dispose();$original.Dispose()
