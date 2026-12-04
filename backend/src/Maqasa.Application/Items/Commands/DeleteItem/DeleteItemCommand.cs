using MediatR;

namespace Maqasa.Application.Items.Commands.DeleteItem;

public sealed record DeleteItemCommand(Guid Id) : IRequest;
