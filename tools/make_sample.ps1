# Draws the picture of the sample skin "sample_maru" (an original round mascot made for this mod).
#   .\tools\make_sample.ps1            writes sample\battle\sample_maru\sample_maru.png
# The regions must stay where sample_maru.atlas says they are.
param([string]$Out = (Join-Path (Split-Path $PSScriptRoot) 'sample\battle\sample_maru\sample_maru.png'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$bmp = New-Object System.Drawing.Bitmap 256, 256, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::FromArgb(0, 0, 0, 0))

function Brush([int]$r, [int]$gr, [int]$b) { New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, $r, $gr, $b)) }
function Pen([int]$r, [int]$gr, [int]$b, [single]$w) { New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, $r, $gr, $b)), $w }

$teal = Brush 63 182 168
$dark = Brush 31 111 104
$belly = Brush 216 243 236
$blush = Brush 244 160 150
$white = Brush 255 255 255
$ink = Brush 34 40 52
$line = Pen 31 111 104 4
$thin = Pen 34 40 52 2.5

# body: region 2,2 140x130. A tuft on top, a round body, a pale belly.
$tuft = New-Object System.Drawing.Drawing2D.GraphicsPath
$tuft.AddBezier(70, 26, 60, 4, 86, 4, 96, 10)
$tuft.AddBezier(96, 10, 86, 14, 82, 22, 80, 28)
$tuft.CloseFigure()
$g.FillPath($dark, $tuft)
$g.FillEllipse($teal, 8, 22, 128, 106)
$g.DrawEllipse($line, 8, 22, 128, 106)
$g.FillEllipse($belly, 52, 70, 66, 50)
$g.FillEllipse($blush, 104, 78, 18, 10)

# eye: region 146,2 28x34. The pupil sits to the right: the mascot looks to the right.
$g.FillEllipse($white, 148, 4, 24, 30)
$g.DrawEllipse($thin, 148, 4, 24, 30)
$g.FillEllipse($ink, 158, 12, 12, 16)
$g.FillEllipse($white, 163, 14, 4, 5)

# foot: region 146,40 44x24
$g.FillEllipse($dark, 148, 42, 40, 20)

# hand: region 146,68 30x30
$g.FillEllipse($teal, 149, 71, 24, 24)
$g.DrawEllipse((Pen 31 111 104 3), 149, 71, 24, 24)

$g.Dispose()
New-Item -ItemType Directory -Force (Split-Path $Out) | Out-Null
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Host "Done: $Out"
