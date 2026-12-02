namespace ZooShop.Core.Exceptions;

/// <summary>Базовий виняток зоомагазину — від нього походять усі інші.</summary>
public class ZooShopException : Exception
{
    public ZooShopException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>Некоректні дані: порожня кличка, від'ємний вік, неправильний телефон.</summary>
public class InvalidInputException : ZooShopException
{
    public InvalidInputException(string message) : base(message) { }
}

/// <summary>Тварину з таким номером не знайдено.</summary>
public class AnimalNotFoundException : ZooShopException
{
    public AnimalNotFoundException(int id) : base($"Тварину з номером {id} не знайдено.") { }
}

/// <summary>Спроба купити тварину, яку вже продано.</summary>
public class AnimalAlreadySoldException : ZooShopException
{
    public AnimalAlreadySoldException(string name) : base($"Тварину «{name}» вже продано.") { }
}

/// <summary>Помилка читання або запису файлу.</summary>
public class StorageException : ZooShopException
{
    public StorageException(string message, Exception inner) : base(message, inner) { }
}
