using Maqasa.Domain.Entities;

namespace Maqasa.Application.Items.Dtos;

public sealed record ItemDto(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc)
{
    public static ItemDto FromEntity(Item item) => new(
        item.Id,
        item.Name,
        item.Description,
        item.Price,
        item.IsActive,
        item.CreatedAtUtc,
        item.UpdatedAtUtc);
}
