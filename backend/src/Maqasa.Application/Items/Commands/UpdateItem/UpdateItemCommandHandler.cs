using Maqasa.Application.Items.Dtos;
using Maqasa.Domain.Exceptions;
using Maqasa.Domain.Repositories;
using MediatR;

namespace Maqasa.Application.Items.Commands.UpdateItem;

public sealed class UpdateItemCommandHandler(IItemRepository items, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateItemCommand, ItemDto>
{
    public async Task<ItemDto> Handle(UpdateItemCommand request, CancellationToken cancellationToken)
    {
        var item = await items.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Item), request.Id);

        item.Update(request.Name, request.Description, request.Price, request.IsActive);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ItemDto.FromEntity(item);
    }
}
