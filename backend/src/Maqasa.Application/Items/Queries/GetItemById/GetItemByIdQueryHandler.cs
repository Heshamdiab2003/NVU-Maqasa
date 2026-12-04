using Maqasa.Application.Items.Dtos;
using Maqasa.Domain.Exceptions;
using Maqasa.Domain.Repositories;
using MediatR;

namespace Maqasa.Application.Items.Queries.GetItemById;

public sealed class GetItemByIdQueryHandler(IItemRepository items)
    : IRequestHandler<GetItemByIdQuery, ItemDto>
{
    public async Task<ItemDto> Handle(GetItemByIdQuery request, CancellationToken cancellationToken)
    {
        var item = await items.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Item), request.Id);

        return ItemDto.FromEntity(item);
    }
}
