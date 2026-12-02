using System.Windows;
using ZooShop.Core.Exceptions;
using ZooShop.Core.Logging;
using ZooShop.Core.Models;

namespace ZooShop.UI;

/// <summary>Вікно покупки: покупець вводить ПІБ і телефон.</summary>
public partial class BuyWindow : Window
{
    public Customer? Customer { get; private set; }

    public BuyWindow(Animal animal, Customer? previous)
    {
        InitializeComponent();
        AnimalText.Text = $"{animal.Species} «{animal.Name}», {animal.Breed}\nДо сплати: {animal.Price:0.00} грн";
        NameBox.Text = previous?.FullName ?? "";
        PhoneBox.Text = previous?.Phone ?? "";
        NameBox.Focus();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Customer = new Customer(NameBox.Text, PhoneBox.Text);   // тут перевіряються дані
            DialogResult = true;
        }
        catch (InvalidInputException ex)
        {
            ErrorText.Text = ex.Message;
            Logger.Warning("Помилка введення: " + ex.Message);
        }
    }
}
