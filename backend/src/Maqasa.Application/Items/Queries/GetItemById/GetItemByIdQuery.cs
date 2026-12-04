using Maqasa.Application.Items.Dtos;
using MediatR;

namespace Maqasa.Application.Items.Queries.GetItemById;

public sealed record GetItemByIdQuery(Guid Id) : IRequest<ItemDto>;
