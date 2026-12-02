using ZooShop.Core.Exceptions;
using ZooShop.Core.Logging;
using ZooShop.Core.Models;
using ZooShop.Core.Shop;
using ZooShop.Core.Storage;

namespace ZooShop.Tests;

public class ZooShopManagerTests : TestFolder
{
    private readonly ZooShopManager _manager;
    private readonly Customer _customer = new("Синиця Артем", "+380671234567");

    public ZooShopManagerTests()
    {
        var animals = new JsonRepository<Animal>(FileIn("animals.json"));
        animals.Add(new Cat(0, "Мурчик", "Британська", 3, 1500));          // Id 1
        animals.Add(new Dog(0, "Рекс", "Лабрадор", 2, 4500, "Великий"));    // Id 2
        animals.Add(new Parrot(0, "Кеша", "Хвилястий", 6, 900, true));      // Id 3
        animals.Add(new Cat(0, "Сніжка", "Шотландська", 4, 2200));          // Id 4
        _manager = new ZooShopManager(animals, new JsonRepository<Purchase>(FileIn("purchases.json")));
    }

    [Fact]
    public void Buy_Available_CreatesPurchaseAndMarksSold()
    {
        Purchase purchase = _manager.Buy(2, _customer);

        Assert.Equal(1, purchase.Id);
        Assert.Equal("Рекс", purchase.AnimalName);
        Assert.Equal(4500m, purchase.Price);
        Assert.True(_manager.GetById(2).IsSold);
        Assert.Single(_manager.GetPurchases());
        Assert.Contains("Покупка №1", File.ReadAllText(Logger.FilePath));
    }

    [Fact]
    public void Buy_AlreadySold_Throws()
    {
        _manager.Buy(1, _customer);

        Assert.Throws<AnimalAlreadySoldException>(() => _manager.Buy(1, _customer));
        Assert.Single(_manager.GetPurchases());     // друга покупка не створилась
    }

    [Fact]
    public void Buy_UnknownId_Throws()
    {
        Assert.Throws<AnimalNotFoundException>(() => _manager.Buy(99, _customer));
    }

    [Fact]
    public void Buy_RaisesEvent()
    {
        string? soldName = null;
        _manager.AnimalSold += p => soldName = p.AnimalName;

        _manager.Buy(3, _customer);

        Assert.Equal("Кеша", soldName);
    }

    [Fact]
    public void GetCatalog_FilterBySpecies_SortByPrice()
    {
        var cats = _manager.GetCatalog("", "Кіт", onlyAvailable: true, PriceSort.MostExpensive)
                           .Select(a => a.Name);

        Assert.Equal(new[] { "Сніжка", "Мурчик" }, cats);
    }

    [Fact]
    public void GetCatalog_OnlyAvailable_HidesSold()
    {
        _manager.Buy(1, _customer);

        Assert.Equal(3, _manager.GetCatalog("", null, onlyAvailable: true, PriceSort.ById).Count);
        Assert.Equal(4, _manager.GetCatalog("", null, onlyAvailable: false, PriceSort.ById).Count);
    }

    [Fact]
    public void Search_Overloads()
    {
        Assert.Single(_manager.Search("лабр"));                       // за породою, без урахування регістру
        Assert.Equal(2, _manager.Search(1000m, 2500m).Count);         // 1500 і 2200
        Assert.Throws<InvalidInputException>(() => _manager.Search(5000m, 100m));
    }

    [Fact]
    public void GetSpecies_DistinctSorted()
    {
        Assert.Equal(new[] { "Кіт", "Папуга", "Собака" }, _manager.GetSpecies());
    }
}
