using ZooShop.Core.Exceptions;
using ZooShop.Core.Models;
using ZooShop.Core.Storage;

namespace ZooShop.Tests;

public class JsonRepositoryTests : TestFolder
{
    [Fact]
    public void Add_AssignsNextId()
    {
        var repo = new JsonRepository<Purchase>(FileIn("p.json"));
        repo.Add(new Purchase());
        repo.Add(new Purchase());

        Assert.Equal(new[] { 1, 2 }, repo.GetAll().Select(p => p.Id));
    }

    [Fact]
    public void SaveAndLoad_KeepsTypesAndSoldState()
    {
        string file = FileIn("animals.json");
        var repo = new JsonRepository<Animal>(file);
        var dog = new Dog(0, "Рекс", "Лабрадор", 2, 4500, "Великий");
        dog.MarkAsSold();
        repo.Add(dog);
        repo.Add(new Fish(0, "Немо", "Клоун", 4, 350, 60));

        var reloaded = new JsonRepository<Animal>(file).GetAll();      // «перезапуск програми»

        var loadedDog = Assert.IsType<Dog>(reloaded[0]);
        Assert.True(loadedDog.IsSold);
        Assert.Equal("Великий", loadedDog.Size);
        Assert.Equal(60, Assert.IsType<Fish>(reloaded[1]).AquariumLiters);
    }

    [Fact]
    public void MissingFile_EmptyList()
    {
        Assert.Empty(new JsonRepository<Animal>(FileIn("none.json")).GetAll());
    }

    [Fact]
    public void CorruptedFile_ThrowsStorageException()
    {
        File.WriteAllText(FileIn("bad.json"), "{ це не JSON");
        Assert.Throws<StorageException>(() => new JsonRepository<Animal>(FileIn("bad.json")));
    }

    [Fact]
    public void InvalidDataInFile_ThrowsStorageException()
    {
        File.WriteAllText(FileIn("price.json"), """[ { "$type": "cat", "Id": 1, "Name": "Мурчик", "Price": -5 } ]""");
        Assert.Throws<StorageException>(() => new JsonRepository<Animal>(FileIn("price.json")));
    }

    [Fact]
    public void Update_UnknownId_Throws()
    {
        var repo = new JsonRepository<Animal>(FileIn("a.json"));
        Assert.Throws<KeyNotFoundException>(() => repo.Update(new Cat(5, "Мурчик", "Британська", 3, 1500)));
    }
}
