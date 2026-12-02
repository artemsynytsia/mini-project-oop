using System.Text.Json.Serialization;
using ZooShop.Core.Exceptions;
using ZooShop.Core.Interfaces;

namespace ZooShop.Core.Models;

/// <summary>
/// Абстрактний базовий клас тварини.
/// JsonDerivedType: у файлі зберігається тип тварини ("$type": "cat"),
/// тому при читанні створюється об'єкт потрібного класу.
/// </summary>
[JsonDerivedType(typeof(Cat), "cat")]
[JsonDerivedType(typeof(Dog), "dog")]
[JsonDerivedType(typeof(Parrot), "parrot")]
[JsonDerivedType(typeof(Fish), "fish")]
public abstract class Animal : IEntity, IPurchasable
{
    private string _name = "";
    private int _ageMonths;
    private decimal _price;

    public int Id { get; set; }

    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidInputException("Кличка тварини не може бути порожньою.");
            _name = value.Trim();
        }
    }

    public string Breed { get; set; } = "";

    public int AgeMonths
    {
        get => _ageMonths;
        set
        {
            if (value < 0)
                throw new InvalidInputException("Вік тварини не може бути від'ємним.");
            _ageMonths = value;
        }
    }

    public decimal Price
    {
        get => _price;
        set
        {
            if (value <= 0)
                throw new InvalidInputException("Ціна має бути більшою за 0.");
            _price = value;
        }
    }

    // Змінити ззовні не можна — лише через MarkAsSold(). JsonInclude дозволяє прочитати з файлу.
    [JsonInclude]
    public bool IsSold { get; private set; }

    [JsonIgnore]
    public abstract string Species { get; }

    protected Animal() { }

    protected Animal(int id, string name, string breed, int ageMonths, decimal price)
    {
        Id = id;
        Name = name;
        Breed = breed;
        AgeMonths = ageMonths;
        Price = price;
    }

    /// <summary>Як доглядати за твариною — кожен вид реалізує по-своєму.</summary>
    public abstract string GetCareInstructions();

    /// <summary>Звук тварини. Нащадки можуть перевизначити.</summary>
    public virtual string MakeSound() => "...";

    /// <summary>Опис для покупця. Нащадки доповнюють його своїми полями.</summary>
    public virtual string GetDescription() =>
        $"{Species} «{Name}»\n" +
        $"Порода: {Breed}\n" +
        $"Вік: {AgeMonths} міс.\n" +
        $"Ціна: {Price:0.00} грн\n" +
        $"Звук: {MakeSound()}\n" +
        $"Догляд: {GetCareInstructions()}";

    public bool CanBePurchased() => !IsSold;

    public void MarkAsSold()
    {
        if (IsSold)
            throw new AnimalAlreadySoldException(Name);
        IsSold = true;
    }

    [JsonIgnore]
    public string StatusText => IsSold ? "Продано" : "В наявності";
}
