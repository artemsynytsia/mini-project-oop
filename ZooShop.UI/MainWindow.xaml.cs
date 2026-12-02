using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using ZooShop.Core.Exceptions;
using ZooShop.Core.Interfaces;
using ZooShop.Core.Logging;
using ZooShop.Core.Models;
using ZooShop.Core.Shop;
using ZooShop.Core.Storage;

namespace ZooShop.UI;

/// <summary>
/// Головне вікно: каталог тварин, покупка, історія покупок і трей.
/// Уся логіка магазину — у бібліотеці ZooShop.Core (клас ZooShopManager).
/// </summary>
public partial class MainWindow : Window
{
    private static readonly string DataFolder = Path.Combine(AppContext.BaseDirectory, "data");

    private readonly ZooShopManager _manager;
    private readonly System.Windows.Forms.NotifyIcon _trayIcon;
    private Customer? _lastCustomer;          // щоб не вводити дані покупця щоразу

    public MainWindow()
    {
        InitializeComponent();

        Logger.FilePath = Path.Combine(AppContext.BaseDirectory, "logs", "zooshop.log");
        Logger.Info("Запуск застосунку");

        _manager = CreateManager();
        _trayIcon = CreateTrayIcon();

        // Підписка на подію: після покупки — сповіщення в треї
        _manager.AnimalSold += purchase =>
            _trayIcon.ShowBalloonTip(3000, "Покупку оформлено",
                $"{purchase.Species} «{purchase.AnimalName}» — {purchase.Price:0.00} грн",
                System.Windows.Forms.ToolTipIcon.Info);

        SpeciesBox.Items.Add("Усі");
        foreach (string species in _manager.GetSpecies())
            SpeciesBox.Items.Add(species);
        SpeciesBox.SelectedIndex = 0;
        SortBox.SelectedIndex = 0;

        RefreshCatalog();
        RefreshPurchases();
    }

    // ===================== Дані =====================

    private static ZooShopManager CreateManager()
    {
        var animals = OpenRepository<Animal>("animals.json");
        var purchases = OpenRepository<Purchase>("purchases.json");

        if (animals.GetAll().Count == 0)              // перший запуск — початковий асортимент
        {
            foreach (Animal animal in DemoData.CreateAnimals())
                animals.Add(animal);
            Logger.Info("Створено початковий асортимент");
        }
        return new ZooShopManager(animals, purchases);
    }

    /// <summary>Відкриває файл даних. Якщо він пошкоджений — зберігає копію .bak і починає заново.</summary>
    private static JsonRepository<T> OpenRepository<T>(string fileName) where T : IEntity
    {
        string path = Path.Combine(DataFolder, fileName);
        try
        {
            return new JsonRepository<T>(path);
        }
        catch (StorageException ex)
        {
            Logger.Error("Помилка читання даних", ex);
            File.Move(path, path + ".bak", overwrite: true);
            MessageBox.Show(ex.Message + "\nСтарий файл перейменовано на .bak, дані створено заново.",
                            "Помилка даних", MessageBoxButton.OK, MessageBoxImage.Warning);
            return new JsonRepository<T>(path);
        }
    }

    private void RefreshCatalog()
    {
        string? species = SpeciesBox.SelectedIndex > 0 ? (string)SpeciesBox.SelectedItem : null;
        var sort = (PriceSort)SortBox.SelectedIndex;

        AnimalsGrid.ItemsSource = _manager.GetCatalog(SearchBox.Text, species,
                                                      OnlyAvailableBox.IsChecked == true, sort);
    }

    private void RefreshPurchases()
    {
        var purchases = _manager.GetPurchases();
        PurchasesGrid.ItemsSource = purchases;
        TotalText.Text = $"Покупок: {purchases.Count}   Сума: {purchases.Sum(p => p.Price):0.00} грн";
    }

    // ===================== Події вікна =====================

    /// <summary>Будь-яка зміна пошуку, виду, сортування чи галочки оновлює таблицю.</summary>
    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (_manager == null)       // подія може спрацювати ще під час InitializeComponent()
            return;
        RefreshCatalog();
    }

    private void AnimalsGrid_SelectionChanged(object sender, RoutedEventArgs e)
    {
        if (AnimalsGrid.SelectedItem is Animal animal)
        {
            DetailsText.Text = animal.GetDescription();        // поліморфний виклик
            BuyButton.IsEnabled = animal.CanBePurchased();
        }
        else
        {
            DetailsText.Text = "Оберіть тварину у списку.";
            BuyButton.IsEnabled = false;
        }
    }

    private void Buy_Click(object sender, RoutedEventArgs e)
    {
        if (AnimalsGrid.SelectedItem is not Animal animal)
            return;

        var buyWindow = new BuyWindow(animal, _lastCustomer) { Owner = this };
        if (buyWindow.ShowDialog() != true)
        {
            StatusText.Text = "Покупку скасовано.";
            return;
        }

        try
        {
            Purchase purchase = _manager.Buy(animal.Id, buyWindow.Customer!);
            _lastCustomer = buyWindow.Customer;
            StatusText.Text = $"Вітаємо! Ви купили: {purchase.Species} «{purchase.AnimalName}» за {purchase.Price:0.00} грн.";
        }
        catch (ZooShopException ex)          // уже продано, не знайдено, помилка збереження
        {
            Logger.Warning(ex.Message);
            MessageBox.Show(ex.Message, "Увага", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        RefreshCatalog();
        RefreshPurchases();
    }

    // ===================== Системний трей =====================

    private System.Windows.Forms.NotifyIcon CreateTrayIcon()
    {
        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Відкрити", null, (s, e) => RestoreFromTray());
        menu.Items.Add("Вихід", null, (s, e) => Close());

        var icon = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "Зоомагазин «Лапка»",
            ContextMenuStrip = menu,
            Visible = true
        };
        icon.DoubleClick += (s, e) => RestoreFromTray();
        return icon;
    }

    /// <summary>При згортанні вікно ховається, програма лишається в треї.</summary>
    private void Window_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            Hide();
            _trayIcon.ShowBalloonTip(2000, "Зоомагазин",
                "Програма працює у треї. Двічі клацніть на іконці, щоб відкрити.",
                System.Windows.Forms.ToolTipIcon.Info);
            Logger.Info("Застосунок згорнуто в трей");
        }
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        Logger.Info("Завершення роботи застосунку");
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
    }

    // ===================== Меню =====================

    private void MenuToTray_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MenuOpenLog_Click(object sender, RoutedEventArgs e)
    {
        if (File.Exists(Logger.FilePath))
            Process.Start(new ProcessStartInfo(Logger.FilePath) { UseShellExecute = true });
    }

    private void MenuExit_Click(object sender, RoutedEventArgs e) => Close();
}
