using Maqasa.Application.Items.Dtos;
using Maqasa.Domain.Entities;
using Maqasa.Domain.Repositories;
using MediatR;

namespace Maqasa.Application.Items.Commands.CreateItem;

public sealed class CreateItemCommandHandler(IItemRepository items, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateItemCommand, ItemDto>
{
    public async Task<ItemDto> Handle(CreateItemCommand request, CancellationToken cancellationToken)
    {
        var item = Item.Create(request.Name, request.Description, request.Price);
        await items.AddAsync(item, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ItemDto.FromEntity(item);
    }
}
