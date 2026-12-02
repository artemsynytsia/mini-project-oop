using ZooShop.Core.Interfaces;

namespace ZooShop.Core.Models;

/// <summary>Покупка: хто, яку тварину, коли і за скільки купив.</summary>
public class Purchase : IEntity
{
    public int Id { get; set; }
    public int AnimalId { get; set; }
    public string AnimalName { get; set; } = "";
    public string Species { get; set; } = "";
    public decimal Price { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public DateTime Date { get; set; }

    public Purchase() { }

    public Purchase(Animal animal, Customer customer)
    {
        AnimalId = animal.Id;
        AnimalName = animal.Name;
        Species = animal.Species;
        Price = animal.Price;
        CustomerName = customer.FullName;
        CustomerPhone = customer.Phone;
        Date = DateTime.Now;
    }
}
