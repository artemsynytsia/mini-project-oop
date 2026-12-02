using ZooShop.Core.Exceptions;
using ZooShop.Core.Models;

namespace ZooShop.Tests;

public class AnimalTests
{
    [Fact]
    public void Constructor_ValidData_CreatesAnimal()
    {
        var cat = new Cat(1, "Мурчик", "Британська", 3, 1500);

        Assert.Equal("Мурчик", cat.Name);
        Assert.Equal("Кіт", cat.Species);
        Assert.True(cat.CanBePurchased());
    }

    [Fact]
    public void Constructor_EmptyName_Throws()
    {
        Assert.Throws<InvalidInputException>(() => new Dog(1, "  ", "Лабрадор", 2, 4500, "Великий"));
    }

    [Theory]
    [InlineData(0)]      // граничне значення
    [InlineData(-100)]   // некоректне значення
    public void Constructor_NotPositivePrice_Throws(int price)
    {
        Assert.Throws<InvalidInputException>(() => new Parrot(1, "Кеша", "Хвилястий", 6, price, true));
    }

    [Fact]
    public void Constructor_NegativeAge_Throws()
    {
        Assert.Throws<InvalidInputException>(() => new Fish(1, "Немо", "Клоун", -1, 350, 60));
    }

    [Fact]
    public void MarkAsSold_Twice_Throws()
    {
        var cat = new Cat(1, "Мурчик", "Британська", 3, 1500);
        cat.MarkAsSold();

        Assert.False(cat.CanBePurchased());
        Assert.Throws<AnimalAlreadySoldException>(() => cat.MarkAsSold());
    }

    [Fact]
    public void Polymorphism_SameMethod_DifferentResult()
    {
        List<Animal> animals = new()
        {
            new Cat(1, "Мурчик", "Британська", 3, 1500),
            new Dog(2, "Рекс", "Лабрадор", 2, 4500, "Великий"),
            new Parrot(3, "Кеша", "Хвилястий", 6, 900, true),
            new Fish(4, "Немо", "Клоун", 4, 350, 60)
        };

        var sounds = animals.Select(a => a.MakeSound()).ToList();

        Assert.Equal(new[] { "Мяу!", "Гав!", "Привіт!", "..." }, sounds);   // рибка — базова версія
        Assert.Contains("Розмір: Великий", animals[1].GetDescription());
    }
}
