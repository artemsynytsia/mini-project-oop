using System.Text.Json.Serialization;

namespace ZooShop.Core.Models;

public class Cat : Animal
{
    [JsonIgnore] public override string Species => "Кіт";

    public Cat() { }

    public Cat(int id, string name, string breed, int ageMonths, decimal price)
        : base(id, name, breed, ageMonths, price) { }

    public override string MakeSound() => "Мяу!";

    public override string GetCareInstructions() =>
        "Лоток, кігтеточка, розчісування 1–2 рази на тиждень.";
}

public class Dog : Animal
{
    [JsonIgnore] public override string Species => "Собака";
    public string Size { get; set; } = "";

    public Dog() { }

    public Dog(int id, string name, string breed, int ageMonths, decimal price, string size)
        : base(id, name, breed, ageMonths, price)
    {
        Size = size;
    }

    public override string MakeSound() => "Гав!";

    public override string GetCareInstructions() =>
        "Прогулянки двічі на день, щорічне щеплення.";

    public override string GetDescription() =>
        base.GetDescription() + $"\nРозмір: {Size}";
}

public class Parrot : Animal
{
    [JsonIgnore] public override string Species => "Папуга";
    public bool CanTalk { get; set; }

    public Parrot() { }

    public Parrot(int id, string name, string breed, int ageMonths, decimal price, bool canTalk)
        : base(id, name, breed, ageMonths, price)
    {
        CanTalk = canTalk;
    }

    public override string MakeSound() => CanTalk ? "Привіт!" : "Чірік!";

    public override string GetCareInstructions() =>
        "Простора клітка, зернова суміш, свіжі фрукти.";

    public override string GetDescription() =>
        base.GetDescription() + $"\nВміє говорити: {(CanTalk ? "так" : "ні")}";
}

public class Fish : Animal
{
    [JsonIgnore] public override string Species => "Рибка";
    public int AquariumLiters { get; set; }

    public Fish() { }

    public Fish(int id, string name, string breed, int ageMonths, decimal price, int aquariumLiters)
        : base(id, name, breed, ageMonths, price)
    {
        AquariumLiters = aquariumLiters;
    }

    // MakeSound() не перевизначено — рибка використовує базову версію "..."

    public override string GetCareInstructions() =>
        $"Акваріум від {AquariumLiters} л, підміна води раз на тиждень.";
}
