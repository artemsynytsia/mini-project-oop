using ZooShop.Core.Logging;

// Тести використовують спільний статичний Logger, тому виконуються по черзі
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace ZooShop.Tests;

/// <summary>Тимчасова папка для файлів тесту; видаляється після тесту.</summary>
public abstract class TestFolder : IDisposable
{
    protected readonly string Dir = Path.Combine(Path.GetTempPath(), "zooshop-tests-" + Guid.NewGuid());

    protected TestFolder()
    {
        Directory.CreateDirectory(Dir);
        Logger.FilePath = Path.Combine(Dir, "test.log");
    }

    protected string FileIn(string name) => Path.Combine(Dir, name);

    public void Dispose() => Directory.Delete(Dir, recursive: true);
}
