using ZooShop.Core.Exceptions;
using ZooShop.Core.Interfaces;
using ZooShop.Core.Logging;
using ZooShop.Core.Models;

namespace ZooShop.Core.Shop;

/// <summary>
/// Логіка зоомагазину: каталог, пошук і покупка.
/// Дані отримує лише через репозиторії, про вікна нічого не знає.
/// </summary>
public class ZooShopManager
{
    private readonly IRepository<Animal> _animals;
    private readonly IRepository<Purchase> _purchases;

    /// <summary>Подія «тварину продано» — на неї підписується вікно (сповіщення в треї).</summary>
    public event Action<Purchase>? AnimalSold;

    public ZooShopManager(IRepository<Animal> animals, IRepository<Purchase> purchases)
    {
        _animals = animals;
        _purchases = purchases;
    }

    public Animal GetById(int id) =>
        _animals.GetById(id) ?? throw new AnimalNotFoundException(id);

    /// <summary>Список видів для фільтра.</summary>
    public List<string> GetSpecies() =>
        _animals.GetAll().Select(a => a.Species).Distinct().OrderBy(s => s).ToList();

    /// <summary>Каталог з урахуванням пошуку, виду, наявності та сортування.</summary>
    public List<Animal> GetCatalog(string search, string? species, bool onlyAvailable, PriceSort sort)
    {
        var result = Search(search)
            .Where(a => species == null || a.Species == species)
            .Where(a => !onlyAvailable || a.CanBePurchased());

        return sort switch
        {
            PriceSort.Cheapest => result.OrderBy(a => a.Price).ToList(),
            PriceSort.MostExpensive => result.OrderByDescending(a => a.Price).ToList(),
            _ => result.OrderBy(a => a.Id).ToList()
        };
    }

    /// <summary>Пошук за кличкою або породою.</summary>
    public List<Animal> Search(string text) =>
        _animals.GetAll()
            .Where(a => a.Name.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase) ||
                        a.Breed.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();

    /// <summary>Пошук за діапазоном ціни (перевантаження методу Search).</summary>
    public List<Animal> Search(decimal minPrice, decimal maxPrice)
    {
        if (minPrice > maxPrice)
            throw new InvalidInputException("Мінімальна ціна не може бути більшою за максимальну.");
        return _animals.GetAll().Where(a => a.Price >= minPrice && a.Price <= maxPrice).ToList();
    }

    /// <summary>Покупка тварини.</summary>
    public Purchase Buy(int animalId, Customer customer)
    {
        Animal animal = GetById(animalId);

        animal.MarkAsSold();              // кине AnimalAlreadySoldException, якщо вже продана
        _animals.Update(animal);

        var purchase = new Purchase(animal, customer);
        _purchases.Add(purchase);

        Logger.Info($"Покупка №{purchase.Id}: {customer.FullName} купив(ла) {animal.Species} «{animal.Name}» за {animal.Price:0.00} грн");
        AnimalSold?.Invoke(purchase);
        return purchase;
    }

    /// <summary>Історія покупок, найновіші зверху.</summary>
    public List<Purchase> GetPurchases() =>
        _purchases.GetAll().OrderByDescending(p => p.Date).ToList();
}
