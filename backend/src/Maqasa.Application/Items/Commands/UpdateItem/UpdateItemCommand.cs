using Maqasa.Application.Items.Dtos;
using MediatR;

namespace Maqasa.Application.Items.Commands.UpdateItem;

public sealed record UpdateItemCommand(Guid Id, string Name, string Description, decimal Price, bool IsActive)
    : IRequest<ItemDto>;
