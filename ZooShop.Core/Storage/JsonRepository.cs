using System.Text.Encodings.Web;
using System.Text.Json;
using ZooShop.Core.Exceptions;
using ZooShop.Core.Interfaces;

namespace ZooShop.Core.Storage;

/// <summary>
/// Зберігає список об'єктів у JSON-файлі.
/// При створенні читає файл, після кожної зміни — записує його знову.
/// </summary>
public class JsonRepository<T> : IRepository<T> where T : IEntity
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping   // кирилиця у файлі без \u-кодів
    };

    private readonly string _filePath;
    private List<T> _items = new();

    public JsonRepository(string filePath)
    {
        _filePath = filePath;
        Load();
    }

    public void Add(T item)
    {
        item.Id = _items.Count == 0 ? 1 : _items.Max(i => i.Id) + 1;   // наступний вільний номер
        _items.Add(item);
        Save();
    }

    public void Update(T item)
    {
        int index = _items.FindIndex(i => i.Id == item.Id);
        if (index < 0)
            throw new KeyNotFoundException($"Об'єкт з номером {item.Id} не знайдено.");
        _items[index] = item;
        Save();
    }

    public List<T> GetAll() => _items.ToList();

    public T? GetById(int id) => _items.FirstOrDefault(i => i.Id == id);

    private void Load()
    {
        if (!File.Exists(_filePath))
            return;                                   // перший запуск — файлу ще немає

        try
        {
            string json = File.ReadAllText(_filePath);
            _items = JsonSerializer.Deserialize<List<T>>(json, Options) ?? new List<T>();
        }
        catch (JsonException ex)
        {
            throw new StorageException($"Файл «{_filePath}» пошкоджений.", ex);
        }
        catch (InvalidInputException ex)              // у файлі, наприклад, від'ємна ціна
        {
            throw new StorageException($"Файл «{_filePath}» містить некоректні дані.", ex);
        }
        catch (IOException ex)
        {
            throw new StorageException($"Не вдалося прочитати файл «{_filePath}».", ex);
        }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_filePath))!);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(_items, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Не вдалося зберегти файл «{_filePath}».", ex);
        }
    }
}
