using ZooShop.Core.Models;

namespace ZooShop.Core.Shop;

/// <summary>Початковий асортимент для першого запуску.</summary>
public static class DemoData
{
    public static List<Animal> CreateAnimals() => new()
    {
        new Cat(0, "Мурчик", "Британська", 3, 1500),
        new Cat(0, "Сніжка", "Шотландська висловуха", 4, 2200),
        new Dog(0, "Рекс", "Лабрадор", 2, 4500, "Великий"),
        new Dog(0, "Бусинка", "Чихуахуа", 3, 3800, "Малий"),
        new Parrot(0, "Кеша", "Хвилястий", 6, 900, true),
        new Parrot(0, "Ара", "Корела", 8, 1300, false),
        new Fish(0, "Немо", "Клоун", 4, 350, 60),
        new Fish(0, "Золотко", "Золота рибка", 5, 120, 40)
    };
}
