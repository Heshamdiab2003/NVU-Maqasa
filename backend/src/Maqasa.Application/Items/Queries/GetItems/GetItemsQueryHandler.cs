using Maqasa.Application.Items.Dtos;
using Maqasa.Domain.Repositories;
using MediatR;

namespace Maqasa.Application.Items.Queries.GetItems;

public sealed class GetItemsQueryHandler(IItemRepository items)
    : IRequestHandler<GetItemsQuery, IReadOnlyList<ItemDto>>
{
    public async Task<IReadOnlyList<ItemDto>> Handle(GetItemsQuery request, CancellationToken cancellationToken)
    {
        var entities = await items.GetAllAsync(cancellationToken);
        return entities.Select(ItemDto.FromEntity).ToList();
    }
}
