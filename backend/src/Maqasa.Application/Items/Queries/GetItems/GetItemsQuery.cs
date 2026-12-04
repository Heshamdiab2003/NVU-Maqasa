using Maqasa.Application.Items.Dtos;
using MediatR;

namespace Maqasa.Application.Items.Queries.GetItems;

public sealed record GetItemsQuery : IRequest<IReadOnlyList<ItemDto>>;
