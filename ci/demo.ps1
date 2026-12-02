# Демонстраційний запис роботи ZooShop: рух мишки, кліки, введення тексту, запис екрана ffmpeg.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms

Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class Native {
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    public struct POINT { public int X; public int Y; }
}
"@
[Native]::SetProcessDPIAware() | Out-Null
try { Set-DisplayResolution -Width 1280 -Height 720 -Force -ErrorAction Stop } catch { Write-Host "Resolution unchanged: $_" }

$AE = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]

function MoveTo([int]$x, [int]$y) {
    $p = New-Object Native+POINT
    [Native]::GetCursorPos([ref]$p) | Out-Null
    $steps = 25
    for ($i = 1; $i -le $steps; $i++) {
        $nx = [int]($p.X + ($x - $p.X) * $i / $steps)
        $ny = [int]($p.Y + ($y - $p.Y) * $i / $steps)
        [Native]::SetCursorPos($nx, $ny) | Out-Null
        Start-Sleep -Milliseconds 18
    }
}
function Center($el) {
    $r = $el.Current.BoundingRectangle
    return @([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2))
}
function ClickAt($el, [int]$pauseMs = 1200, [switch]$Right) {
    $c = Center $el
    MoveTo $c[0] $c[1]
    Start-Sleep -Milliseconds 250
    if ($Right) { $d = 0x0008; $u = 0x0010 } else { $d = 0x0002; $u = 0x0004 }
    [Native]::mouse_event($d, 0, 0, 0, [IntPtr]::Zero)
    [Native]::mouse_event($u, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds $pauseMs
}
function TypeText([string]$text) {
    foreach ($ch in $text.ToCharArray()) {
        $k = [string]$ch
        if ('+^%~(){}[]'.Contains($k)) { $k = '{' + $k + '}' }
        [System.Windows.Forms.SendKeys]::SendWait($k)
        Start-Sleep -Milliseconds 90
    }
    Start-Sleep -Milliseconds 600
}
function ClearBox() {
    [System.Windows.Forms.SendKeys]::SendWait('^a')
    [System.Windows.Forms.SendKeys]::SendWait('{BACKSPACE}')
    Start-Sleep -Milliseconds 400
}
function Wait-El($root, $prop, [string]$value, [int]$timeoutSec = 15) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($prop, $value)
    $deadline = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $deadline) {
        $el = $root.FindFirst($TS::Descendants, $cond)
        if ($el) { return $el }
        Start-Sleep -Milliseconds 300
    }
    throw "Not found: $value"
}
function ById($root, [string]$id) { Wait-El $root $AE::AutomationIdProperty $id }
function ByName($root, [string]$name) { Wait-El $root $AE::NameProperty $name }
# Пункт випадаючого списку (щоб не сплутати з однойменною клітинкою таблиці)
function ListItem([string]$name, [int]$timeoutSec = 10) {
    $cond = New-Object System.Windows.Automation.AndCondition(
        (New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $name)),
        (New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::ListItem)))
    $deadline = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $deadline) {
        $el = $AE::RootElement.FindFirst($TS::Descendants, $cond)
        if ($el) { return $el }
        Start-Sleep -Milliseconds 300
    }
    throw "List item not found: $name"
}

# Вікна раннера — згорнути
Get-Process | Where-Object { $_.MainWindowHandle -ne 0 } | ForEach-Object { [Native]::ShowWindow($_.MainWindowHandle, 6) | Out-Null }

$demoDir = Join-Path $PWD 'demo'
New-Item -ItemType Directory -Force -Path $demoDir | Out-Null
$video = Join-Path $demoDir 'zooshop-demo.mp4'

$exe = Resolve-Path 'ZooShop.UI/bin/Release/net8.0-windows/ZooShop.exe'
$appDir = Split-Path $exe
Remove-Item (Join-Path $appDir 'data') -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $appDir 'logs') -Recurse -Force -ErrorAction SilentlyContinue

# ---------- старт запису ----------
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = 'ffmpeg'
$psi.Arguments = "-y -f gdigrab -framerate 20 -draw_mouse 1 -i desktop -vf scale=1280:-2 -c:v libx264 -preset veryfast -crf 26 -pix_fmt yuv420p `"$video`""
$psi.UseShellExecute = $false
$psi.RedirectStandardInput = $true
$psi.CreateNoWindow = $true
$ff = [System.Diagnostics.Process]::Start($psi)
Start-Sleep -Seconds 2
[Native]::SetCursorPos(640, 360) | Out-Null

try {
    # 1. Запуск програми
    $proc = Start-Process -FilePath $exe -WorkingDirectory $appDir -PassThru
    $main = ByName $AE::RootElement 'Зоомагазин ZooShop'
    Start-Sleep -Seconds 2
    $grid = ById $main 'AnimalsGrid'

    # 2. Перегляд тварин: опис змінюється (поліморфізм)
    ClickAt (ByName $grid 'Мурчик') 1800
    ClickAt (ByName $grid 'Кеша') 1800
    ClickAt (ByName $grid 'Немо') 1800

    # 3. Пошук
    ClickAt (ById $main 'SearchBox') 400
    TypeText 'лабр'
    Start-Sleep -Milliseconds 1500
    ClearBox
    Start-Sleep -Milliseconds 800

    # 4. Фільтр за видом і сортування
    ClickAt (ById $main 'SpeciesBox') 700
    ClickAt (ListItem 'Собака') 1200
    ClickAt (ById $main 'SortBox') 700
    ClickAt (ListItem 'Спочатку дорожчі') 1800
    ClickAt (ById $main 'SpeciesBox') 700
    ClickAt (ListItem 'Усі') 1000
    ClickAt (ById $main 'SortBox') 700
    ClickAt (ListItem 'За номером') 1000

    # 5. Покупка: спершу неправильний телефон
    $grid = ById $main 'AnimalsGrid'
    ClickAt (ByName $grid 'Рекс') 1500
    ClickAt (ById $main 'BuyButton') 1200
    $buy = ByName $AE::RootElement 'Оформлення покупки'
    ClickAt (ById $buy 'NameBox') 300
    ClearBox
    TypeText 'Синиця Артем'
    ClickAt (ById $buy 'PhoneBox') 300
    TypeText '12345'
    ClickAt (ByName $buy 'Підтвердити покупку') 2500

    # 6. Виправляємо телефон і купуємо
    ClickAt (ById $buy 'PhoneBox') 300
    ClearBox
    TypeText '+380671234567'
    ClickAt (ByName $buy 'Підтвердити покупку') 3000

    # 7. Мої покупки
    ClickAt (ByName $main 'Мої покупки') 3000
    ClickAt (ByName $main 'Каталог тварин') 1200

    # 8. Показати продану тварину: зняти галочку «Лише в наявності»
    ClickAt (ById $main 'OnlyAvailableBox') 1500
    $grid = ById $main 'AnimalsGrid'
    ClickAt (ByName $grid 'Рекс') 2500
    ClickAt (ById $main 'OnlyAvailableBox') 1200

    # 9. Згортання в трей і відновлення
    ClickAt (ByName $main 'Програма') 800
    ClickAt (ByName $AE::RootElement 'Згорнути в трей') 2500
    try {
        $iconCond = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, 'Зоомагазин ZooShop')
        $icon = $null
        foreach ($attempt in 1..2) {
            foreach ($e in $AE::RootElement.FindAll($TS::Descendants, $iconCond)) {
                if ($e.Current.ControlType -ne [System.Windows.Automation.ControlType]::Window) { $icon = $e }
            }
            if ($icon) { break }
            $chev = $AE::RootElement.FindFirst($TS::Descendants, (New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, 'Show Hidden Icons')))
            if ($chev) { ClickAt $chev 1200 }
        }
        if ($icon) {
            ClickAt $icon 1800 -Right
            ClickAt (ByName $AE::RootElement 'Відкрити') 2500
        }
    } catch { Write-Host "Tray step: $_" }
}
catch { Write-Host "Demo step failed: $_" }
finally {
    Start-Sleep -Seconds 1
    $ff.StandardInput.Write('q')
    $ff.StandardInput.Close()
    $ff.WaitForExit(30000) | Out-Null
    Get-Process ZooShop -ErrorAction SilentlyContinue | Stop-Process -Force
}

Copy-Item (Join-Path $appDir 'logs/zooshop.log') $demoDir -ErrorAction SilentlyContinue
Get-Item $video | Select-Object Name, Length | Format-List
