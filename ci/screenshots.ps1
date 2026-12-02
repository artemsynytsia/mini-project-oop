# Запускає ZooShop на Windows-раннері GitHub, натискає потрібні елементи через UI Automation
# і зберігає скріншоти у папку screenshots.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms

Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class Native {
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    public static void RightClick(int x, int y) {
        SetCursorPos(x, y);
        mouse_event(0x0008, 0, 0, 0, IntPtr.Zero);
        mouse_event(0x0010, 0, 0, 0, IntPtr.Zero);
    }
    public static void Click(int x, int y) {
        SetCursorPos(x, y);
        mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
        mouse_event(0x0004, 0, 0, 0, IntPtr.Zero);
    }
}
"@
[Native]::SetProcessDPIAware() | Out-Null

# Більший екран, якщо раннер дозволяє
try { Set-DisplayResolution -Width 1600 -Height 900 -Force -ErrorAction Stop } catch { Write-Host "Resolution unchanged: $_" }

$out = Join-Path $PWD 'screenshots'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$AE = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]

function Shot([string]$name, $element) {
    Start-Sleep -Milliseconds 800
    if ($element) {
        $r = $element.Current.BoundingRectangle
        $x = [int]$r.X; $y = [int]$r.Y; $w = [int]$r.Width; $h = [int]$r.Height
    } else {
        $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
        $x = 0; $y = 0; $w = $b.Width; $h = $b.Height
    }
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($x, $y, 0, 0, $bmp.Size)
    $bmp.Save((Join-Path $out "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    Write-Host "Saved $name.png"
}

function Find($root, [string]$automationId, [int]$timeoutSec = 15) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($AE::AutomationIdProperty, $automationId)
    $deadline = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $deadline) {
        $el = $root.FindFirst($TS::Descendants, $cond)
        if ($el) { return $el }
        Start-Sleep -Milliseconds 300
    }
    throw "Element '$automationId' not found"
}

function FindByName($root, [string]$name, [int]$timeoutSec = 15) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $name)
    $deadline = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $deadline) {
        $el = $root.FindFirst($TS::Descendants, $cond)
        if ($el) { return $el }
        Start-Sleep -Milliseconds 300
    }
    throw "Element named '$name' not found"
}

# Натискання: спершу через UI Automation (Invoke / Select), інакше — кліком миші
function ClickEl($el) {
    $o = $null
    if ($el.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern, [ref]$o)) {
        $o.Invoke()
    } elseif ($el.TryGetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern, [ref]$o)) {
        $o.Select()
    } else {
        $r = $el.Current.BoundingRectangle
        [Native]::Click([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2))
    }
    Start-Sleep -Milliseconds 900
}

function SetText($el, [string]$text) {
    $vp = $el.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
    $vp.SetValue($text)
}

function WindowByTitle([string]$title, [int]$timeoutSec = 30) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $title)
    $deadline = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $deadline) {
        $w = $AE::RootElement.FindFirst($TS::Descendants, $cond)
        if ($w) { return $w }
        Start-Sleep -Milliseconds 500
    }
    throw "Window '$title' not found"
}

# Згорнути вікна раннера, щоб не заважали
Get-Process | Where-Object { $_.MainWindowHandle -ne 0 } | ForEach-Object { [Native]::ShowWindow($_.MainWindowHandle, 6) | Out-Null }


# ---------- запуск програми ----------
$exe = Resolve-Path 'ZooShop.UI/bin/Release/net8.0-windows/ZooShop.exe'
$proc = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -PassThru
$main = WindowByTitle 'Зоомагазин ZooShop'
[Native]::SetForegroundWindow([IntPtr]$main.Current.NativeWindowHandle) | Out-Null
Start-Sleep -Seconds 2

# 1. Каталог з обраною твариною
$grid = Find $main 'AnimalsGrid'
$rowCond = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::DataItem)
$rows = $grid.FindAll($TS::Descendants, $rowCond)
ClickEl $rows.Item(2)          # третя тварина — собака «Рекс»
Shot '01_catalog' $main

# 2. Вікно покупки з помилкою в телефоні
ClickEl (Find $main 'BuyButton')
$buy = WindowByTitle 'Оформлення покупки'
SetText (Find $buy 'NameBox') 'Синиця Артем'
SetText (Find $buy 'PhoneBox') '12345'
ClickEl (FindByName $buy 'Підтвердити покупку')
Shot '02_buy_error' $buy

# 3. Успішна покупка + сповіщення в треї
SetText (Find $buy 'PhoneBox') '+380671234567'
ClickEl (FindByName $buy 'Підтвердити покупку')
Start-Sleep -Seconds 2
Shot '03_after_purchase' $main

# 4. Вкладка «Мої покупки»
ClickEl (FindByName $main 'Мої покупки')
Shot '04_purchases' $main

# 5. Пошук і фільтр
ClickEl (FindByName $main 'Каталог тварин')
SetText (Find $main 'SearchBox') 'лабр'
Start-Sleep -Seconds 1
Shot '05_search' $main
SetText (Find $main 'SearchBox') ''

# 6. Згортання в трей
$wp = $main.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern)
$wp.SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Minimized)
Start-Sleep -Seconds 2
# Іконка в треї: шукаємо її (за потреби відкриваємо приховані значки) і відкриваємо контекстне меню
try {
    $iconCond = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, 'Зоомагазин ZooShop')
    $icon = $null
    foreach ($attempt in 1..2) {
        $all = $AE::RootElement.FindAll($TS::Descendants, $iconCond)
        foreach ($e in $all) { if ($e.Current.ControlType -ne [System.Windows.Automation.ControlType]::Window) { $icon = $e } }
        if ($icon) { break }
        $chevCond = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, 'Show Hidden Icons')
        $chev = $AE::RootElement.FindFirst($TS::Descendants, $chevCond)
        if ($chev) { ClickEl $chev; Start-Sleep -Seconds 1 }
    }
    if ($icon) {
        $r = $icon.Current.BoundingRectangle
        [Native]::RightClick([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2))
        Start-Sleep -Seconds 1
    } else { Write-Host 'Tray icon not found' }
} catch { Write-Host "Tray step: $_" }
Shot '06_tray_fullscreen' $null

# Журнал і дані після першого сеансу
$appDir = Split-Path $exe
Copy-Item (Join-Path $appDir 'data/*.json') $out -ErrorAction SilentlyContinue
Stop-Process -Id $proc.Id -Force
Start-Sleep -Seconds 2

function SelectCombo($combo, [string]$itemName) {
    $ec = $combo.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern)
    $ec.Expand(); Start-Sleep -Milliseconds 600
    $item = FindByName $combo $itemName
    $item.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Milliseconds 400
    try { $ec.Collapse() } catch { }
    Start-Sleep -Milliseconds 600
}

# 7. Перезапуск: дані збереглися
$proc = Start-Process -FilePath $exe -WorkingDirectory $appDir -PassThru
$main = WindowByTitle 'Зоомагазин ZooShop'
Start-Sleep -Seconds 2
ClickEl (FindByName $main 'Мої покупки')
Shot '07_restart_purchases' $main
ClickEl (FindByName $main 'Каталог тварин')

# 8. Фільтр за видом і сортування
try {
    SelectCombo (Find $main 'SpeciesBox') 'Папуга'
    SelectCombo (Find $main 'SortBox') 'Спочатку дешевші'
    Shot '08_filter_sort' $main
} catch { Write-Host "Filter step: $_" }
Stop-Process -Id $proc.Id -Force
Start-Sleep -Seconds 2

# 9. Пошкоджений файл даних
Set-Content -Path (Join-Path $appDir 'data/animals.json') -Value '{ це не JSON' -Encoding UTF8
$proc = Start-Process -FilePath $exe -WorkingDirectory $appDir -PassThru
try {
    $err = WindowByTitle 'Помилка даних' 20
    Shot '09_corrupted_file' $err
    ClickEl (FindByName $err 'OK')
    $main = WindowByTitle 'Зоомагазин ZooShop'
    Start-Sleep -Seconds 2
    Shot '10_after_recovery' $main
} catch { Write-Host "Corrupted step: $_" }
Get-ChildItem (Join-Path $appDir 'data') | Select-Object Name, Length | Format-Table | Out-String | Set-Content (Join-Path $out 'data_files_after_recovery.txt')
Copy-Item (Join-Path $appDir 'logs/zooshop.log') $out -ErrorAction SilentlyContinue
Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
Write-Host 'Done'
