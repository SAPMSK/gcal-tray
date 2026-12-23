# Генератор иконки GCalTray (src/GCalTray/Assets/app.ico).
# Рисует календарик в нескольких размерах и упаковывает PNG-кадры в .ico.
# Запуск:  Invoke-Expression (Get-Content -Raw tools\make-icon.ps1)
# Цвета меняются в блоке «палитра» ниже.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$icoPath = Join-Path $PSScriptRoot '..\src\GCalTray\Assets\app.ico'

# --- палитра (оранжевая) ---
$colorBackground = [System.Drawing.Color]::FromArgb(255, 245, 124, 0)   # #F57C00 — фон
$colorHeader = [System.Drawing.Color]::FromArgb(255, 230, 81, 0)        # #E65100 — шапка страницы
$colorDots = [System.Drawing.Color]::FromArgb(255, 245, 124, 0)         # #F57C00 — точки-дни
$colorPage = [System.Drawing.Color]::White

function New-RoundedPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function New-Frame([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)
    $f = [single]$size

    # Фона нет: рисуем только сам календарик, остальное прозрачное.
    # Страница
    $px = $f * 0.11; $py = $f * 0.19; $pw = $f * 0.78; $ph = $f * 0.72
    $radius = [single]($f * 0.12)
    $page = New-RoundedPath $px $py $pw $ph $radius
    $pageBrush = New-Object System.Drawing.SolidBrush $colorPage
    $g.FillPath($pageBrush, $page)

    # Шапка страницы
    $g.SetClip($page)
    $headerBrush = New-Object System.Drawing.SolidBrush $colorHeader
    $g.FillRectangle($headerBrush, $px, $py, $pw, $ph * 0.30)
    $g.ResetClip()

    # Петельки — над страницей, оранжевые (видны и на тёмной, и на светлой панели)
    $pinBrush = New-Object System.Drawing.SolidBrush $colorHeader
    $pinWidth = [single]($f * 0.075)
    $pinTop = [single]($f * 0.07)
    $pinHeight = [single]($f * 0.20)
    $pinRadius = [single]($pinWidth / 2)
    $g.FillPath($pinBrush, (New-RoundedPath ([single]($px + $pw * 0.20)) $pinTop $pinWidth $pinHeight $pinRadius))
    $g.FillPath($pinBrush, (New-RoundedPath ([single]($px + $pw * 0.72)) $pinTop $pinWidth $pinHeight $pinRadius))

    # Контур страницы — чтобы календарик не сливался со светлой панелью задач
    $outline = New-Object System.Drawing.Pen $colorHeader, ([single]([math]::Max(1.0, $f * 0.045)))
    $g.DrawPath($outline, $page)

    # Дни — две строки по три точки
    $dotBrush = New-Object System.Drawing.SolidBrush $colorDots
    $dot = [single]($f * 0.085)
    foreach ($row in 0..1) {
        foreach ($col in 0..2) {
            $dx = [single]($px + $pw * 0.14 + $col * ($pw * 0.27))
            $dy = [single]($py + $ph * 0.46 + $row * ($ph * 0.24))
            $g.FillEllipse($dotBrush, $dx, $dy, $dot, $dot)
        }
    }

    $g.Dispose()
    return $bmp
}

$sizes = 16, 24, 32, 48, 64, 256
$frames = @()
foreach ($size in $sizes) {
    $bmp = New-Frame $size
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $frames += [pscustomobject]@{ Size = $size; Bytes = $ms.ToArray() }
    $ms.Dispose()
    $bmp.Dispose()
}

$out = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($out)
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$frames.Count)
$offset = 6 + 16 * $frames.Count
foreach ($frame in $frames) {
    $dim = if ($frame.Size -ge 256) { [byte]0 } else { [byte]$frame.Size }
    $bw.Write($dim); $bw.Write($dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$frame.Bytes.Length); $bw.Write([uint32]$offset)
    $offset += $frame.Bytes.Length
}
foreach ($frame in $frames) { $bw.Write($frame.Bytes) }
$bw.Flush()

$resolved = [System.IO.Path]::GetFullPath($icoPath)
[System.IO.File]::WriteAllBytes($resolved, $out.ToArray())
$bw.Dispose(); $out.Dispose()
Write-Host ("icon written: {0} ({1} bytes)" -f $resolved, (Get-Item $resolved).Length)
