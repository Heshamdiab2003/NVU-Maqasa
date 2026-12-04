using Maqasa.Application.Items.Dtos;
using MediatR;

namespace Maqasa.Application.Items.Commands.CreateItem;

public sealed record CreateItemCommand(string Name, string Description, decimal Price)
    : IRequest<ItemDto>;
