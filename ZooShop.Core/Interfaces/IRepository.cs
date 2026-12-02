namespace ZooShop.Core.Interfaces;

/// <summary>
/// Сховище об'єктів будь-якого типу T, що має Id (узагальнений інтерфейс).
/// </summary>
public interface IRepository<T> where T : IEntity
{
    void Add(T item);
    void Update(T item);
    List<T> GetAll();
    T? GetById(int id);
}
