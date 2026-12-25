# logo.svg ile aynı çizimi docs/logo.png ve src/icon.ico olarak üretir (kenarlar her boyutta tam piksele oturur).
# Draws the same shape as logo.svg into docs/logo.png and src/icon.ico, snapped to whole pixels at each size.
Add-Type -AssemblyName PresentationCore, WindowsBase
$firca = New-Object Windows.Media.BrushConverter

function Png([int]$n) {
    $k = $n / 256
    $kutu = { param($x, $y, $w, $h, $r)
        $x1 = [Math]::Round($x * $k); $y1 = [Math]::Round($y * $k)
        New-Object Windows.Media.RectangleGeometry (New-Object Windows.Rect $x1, $y1, ([Math]::Round(($x + $w) * $k) - $x1), ([Math]::Round(($y + $h) * $k) - $y1)), ($r * $k), ($r * $k) }
    $v = New-Object Windows.Media.DrawingVisual
    $dc = $v.RenderOpen()
    $dc.PushClip((& $kutu 0 0 256 256 58))
    $dc.DrawGeometry($firca.ConvertFromString('#2B3550'), $null, (& $kutu 0 0 256 256 0))
    $dc.DrawGeometry($firca.ConvertFromString('#F0F2F7'), $null, (& $kutu 48 48 96 32 6))
    $dc.DrawGeometry($firca.ConvertFromString('#FFBF47'), $null, (& $kutu 48 96 260 64 8))
    $dc.DrawGeometry($firca.ConvertFromString('#F0F2F7'), $null, (& $kutu 48 176 96 32 6))
    $dc.Close()
    $b = New-Object Windows.Media.Imaging.RenderTargetBitmap $n, $n, 96, 96, ([Windows.Media.PixelFormats]::Pbgra32)
    $b.Render($v)
    $e = New-Object Windows.Media.Imaging.PngBitmapEncoder
    $e.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($b))
    $m = New-Object IO.MemoryStream
    $e.Save($m)
    , $m.ToArray()
}

[IO.File]::WriteAllBytes("$PSScriptRoot\logo.png", (Png 512))

$boy = 16, 20, 24, 32, 40, 48, 64, 128, 256
$resim = $boy | ForEach-Object { , (Png $_) }
$s = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter $s
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$boy.Count)
$yer = 6 + 16 * $boy.Count
for ($i = 0; $i -lt $boy.Count; $i++) {
    $w.Write([byte]($boy[$i] % 256)); $w.Write([byte]($boy[$i] % 256)); $w.Write([uint16]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$resim[$i].Length); $w.Write([uint32]$yer)
    $yer += $resim[$i].Length
}
$resim | ForEach-Object { $w.Write([byte[]]$_) }
[IO.File]::WriteAllBytes("$PSScriptRoot\..\src\icon.ico", $s.ToArray())
