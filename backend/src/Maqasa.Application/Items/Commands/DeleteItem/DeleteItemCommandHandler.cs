using Maqasa.Domain.Exceptions;
using Maqasa.Domain.Repositories;
using MediatR;

namespace Maqasa.Application.Items.Commands.DeleteItem;

public sealed class DeleteItemCommandHandler(IItemRepository items, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteItemCommand>
{
    public async Task Handle(DeleteItemCommand request, CancellationToken cancellationToken)
    {
        var item = await items.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Item), request.Id);

        items.Remove(item);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
