using Maqasa.Domain.Common;
using Maqasa.Domain.Exceptions;

namespace Maqasa.Domain.Entities;

public sealed class Item : BaseEntity
{
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Item()
    {
    }

    public static Item Create(string name, string description, decimal price)
    {
        Validate(name, description, price);

        return new Item
        {
            Name = name.Trim(),
            Description = description.Trim(),
            Price = price,
            IsActive = true
        };
    }

    public void Update(string name, string description, decimal price, bool isActive)
    {
        Validate(name, description, price);

        Name = name.Trim();
        Description = description.Trim();
        Price = price;
        IsActive = isActive;
        Touch();
    }

    private static void Validate(string name, string description, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Item name is required.");
        }

        if (name.Trim().Length > 120)
        {
            throw new DomainException("Item name cannot exceed 120 characters.");
        }

        if (description.Length > 1000)
        {
            throw new DomainException("Item description cannot exceed 1000 characters.");
        }

        if (price < 0)
        {
            throw new DomainException("Item price cannot be negative.");
        }
    }
}
