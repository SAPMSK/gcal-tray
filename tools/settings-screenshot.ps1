# QA-снимок окна настроек GCalTray: запускает опубликованный exe с временным APPDATA.
param(
  [string]$Exe = (Join-Path $PSScriptRoot '..\out\GCalTray.exe'),
  [string]$Out = (Join-Path $PSScriptRoot '..\qa\settings.png'),
  [string]$Provider = 'google',
  [int]$WaitSec = 5
)

Add-Type -AssemblyName System.Windows.Forms, System.Drawing

$appData = Join-Path $PSScriptRoot '..\qa\appdata'
New-Item -ItemType Directory -Force -Path (Join-Path $appData 'GCalTray') | Out-Null
@{
  Provider          = $Provider
  Accounts          = @('user@gmail.com')
  DefaultAccount    = 'user@gmail.com'
  HotkeyEnabled     = $true
  HotkeyPreset      = 'Ctrl+Alt+C'
  StartWithWindows  = $false
  FirstRunCompleted = $true
  AdsEnabled        = $true
  Ads               = @('Ваша реклама в GCalTray|https://example.ru')
} | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 (Join-Path $appData 'GCalTray\settings.json')

$env:APPDATA = $appData
$env:GCALTRAY_SETTINGS_DIR = Join-Path $appData 'GCalTray'
$env:GCALTRAY_NO_INSTALL = '1'
$env:GCALTRAY_OPEN_SETTINGS = '1'
$env:GCALTRAY_ISOLATED = '1'
$p = Start-Process -FilePath $Exe -PassThru
Start-Sleep -Seconds $WaitSec

Add-Type -AssemblyName System.Windows.Forms
$bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$bmp = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()

$alive = -not $p.HasExited
"alive=$alive pid=$($p.Id) shot=$Out"
if ($alive) { Stop-Process -Id $p.Id -Force }
