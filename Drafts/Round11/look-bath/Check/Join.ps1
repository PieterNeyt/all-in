# Join.ps1 <out> <columns> <png ...> : pictures next to each other. Bright: as many times lighter, only to judge shapes.
param([string]$Out, [int]$Columns, [string[]]$Files, [float]$Bright = 1)
Add-Type -AssemblyName System.Drawing
$all = $Files | ForEach-Object { [System.Drawing.Image]::FromFile((Resolve-Path $_)) }
$w = $all[0].Width; $h = $all[0].Height
$sheet = New-Object System.Drawing.Bitmap ($w * $Columns), ($h * [math]::Ceiling($all.Count / $Columns))
$g = [System.Drawing.Graphics]::FromImage($sheet)
$look = New-Object System.Drawing.Imaging.ImageAttributes
$look.SetGamma(1 / $Bright)
for ($i = 0; $i -lt $all.Count; $i++) { $at = New-Object System.Drawing.Rectangle (($i % $Columns) * $w), ([math]::Floor($i / $Columns) * $h), $w, $h; $g.DrawImage($all[$i], $at, 0, 0, $w, $h, [System.Drawing.GraphicsUnit]::Pixel, $look) }
$g.Dispose(); $sheet.Save($Out); $sheet.Dispose()
