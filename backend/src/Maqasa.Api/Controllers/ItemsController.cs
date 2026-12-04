using Maqasa.Application.Items.Commands.CreateItem;
using Maqasa.Application.Items.Commands.DeleteItem;
using Maqasa.Application.Items.Commands.UpdateItem;
using Maqasa.Application.Items.Queries.GetItemById;
using Maqasa.Application.Items.Queries.GetItems;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Maqasa.Api.Controllers;

[ApiController]
[Route("api/items")]
public sealed class ItemsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var items = await sender.Send(new GetItemsQuery(), cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await sender.Send(new GetItemByIdQuery(id), cancellationToken);
        return Ok(item);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateItemCommand command, CancellationToken cancellationToken)
    {
        var item = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateItemRequest request, CancellationToken cancellationToken)
    {
        var item = await sender.Send(
            new UpdateItemCommand(id, request.Name, request.Description, request.Price, request.IsActive),
            cancellationToken);
        return Ok(item);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteItemCommand(id), cancellationToken);
        return NoContent();
    }
}

public sealed record UpdateItemRequest(string Name, string Description, decimal Price, bool IsActive);
