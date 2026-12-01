Add-Type -AssemblyName System.Drawing

$dir = 'I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets\Resources\UI\Wonders'
$out = 'I:\NewWork2026\SleepBug\_shots\wonders_contact_sheet.png'

# 顺序 = WonderCodex.Entries 顺序（1..21）
$ids = @(
  'wonder_sl_reefflat','wonder_sl_kelp','wonder_sl_coral',
  'wonder_dn_buoy','wonder_dn_whalefall','wonder_dn_irongang',
  'wonder_tw_freighter','wonder_tw_flydutch','wonder_tw_pirate',
  'wonder_ut_ridge','wonder_ut_blacksmoker','wonder_ut_volcano',
  'wonder_mn_saltsnow','wonder_mn_monolith','wonder_mn_beacon',
  'wonder_ab_pillar','wonder_ab_nodule','wonder_ab_heart',
  'wonder_sf_reefedge','wonder_sf_spray','wonder_sf_daybreak'
)
$titles = @(
  '晨曦礁盘','摇曳海草林','璀璨珊瑚礁',
  '沉降的浮标','鲸落遗骸','沉船·铁钢一号',
  '半沉的货轮','飞翔的荷兰人号','幽灵海盗船',
  '暗色岩脊','黑烟囱热泉','海底火山轮廓',
  '盐雪沉积带','无名方碑','午夜灯塔残骸',
  '暗涌岩柱','深渊结核带','深渊之心',
  '晨曦礁盘边缘','浪尖碎光带','破晓天光'
)
$zones = @('阳光','阳光','阳光','晨光','晨光','晨光','暮光','暮光','暮光','暗流','暗流','暗流','午夜','午夜','午夜','无光深渊','无光深渊','无光深渊','水面','水面','水面')

$cellW = 300; $cellH = 340; $img = 256; $cols = 5; $rows = 5
$W = $cellW * $cols; $H = $cellH * $rows

$bmp = [System.Drawing.Bitmap]::new($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'HighQuality'
$g.TextRenderingHint = 'ClearTypeGridFit'
$g.Clear([System.Drawing.Color]::FromArgb(10, 20, 28))

$fontTitle = [System.Drawing.Font]::new('Microsoft YaHei', 15, [System.Drawing.FontStyle]::Bold)
$fontSub = [System.Drawing.Font]::new('Consolas', 11)
$brushTitle = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(226, 236, 244))
$brushSub = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(120, 150, 172))

for ($i = 0; $i -lt $ids.Count; $i++) {
  $col = $i % $cols; $row = [math]::Floor($i / $cols)
  $x = $col * $cellW; $y = $row * $cellH
  $pad = [int](($cellW - $img) / 2)

  # 单元格底板
  $cellRect = [System.Drawing.Rectangle]::new($x + 6, $y + 6, $cellW - 12, $cellH - 12)
  $cellBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(14, 28, 38))
  $g.FillRectangle($cellBrush, $cellRect)
  $cellBrush.Dispose()

  $p = Join-Path $dir ($ids[$i] + '.png')
  try {
    $src = [System.Drawing.Image]::FromFile($p)
    $dest = [System.Drawing.Rectangle]::new(($x + $pad), ($y + 26), $img, $img)
    $g.DrawImage($src, $dest)
    $src.Dispose()
  } catch {
    $g.FillRectangle(([System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(60, 20, 20))), ($x + $pad), ($y + 26), $img, $img)
  }

  $label = ('{0}. {1}' -f ($i + 1), $titles[$i])
  $g.DrawString($label, $fontTitle, $brushTitle, ($x + 10), ($y + 26 + $img + 8))
  $sub = ('{0} / {1}' -f $zones[$i], ($ids[$i] -replace '^wonder_', ''))
  $g.DrawString($sub, $fontSub, $brushSub, ($x + 10), ($y + 26 + $img + 36))
}

$g.Dispose()
$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Output ("saved: " + $out + "  " + $W + "x" + $H)

