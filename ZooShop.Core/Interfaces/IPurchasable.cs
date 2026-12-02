namespace ZooShop.Core.Interfaces;

/// <summary>Те, що можна купити: має ціну і ознаку продажу.</summary>
public interface IPurchasable
{
    decimal Price { get; }
    bool IsSold { get; }

    bool CanBePurchased();
    void MarkAsSold();
}
