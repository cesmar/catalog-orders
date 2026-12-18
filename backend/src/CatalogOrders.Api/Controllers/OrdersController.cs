using CatalogOrders.Api.Extensions;
using CatalogOrders.Application.Abstractions.Authorization;
using CatalogOrders.Application.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogOrders.Api.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] OrderQuery query, CancellationToken cancellationToken) =>
        this.ToActionResult(await orderService.ListAsync(query, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Policies.OrderWrite)]
    public async Task<IActionResult> Create(CreateOrderRequest request, CancellationToken cancellationToken) =>
        this.ToCreatedResult(
            await orderService.CreateAsync(request, cancellationToken),
            order => $"/api/orders/{order.Id}");

    [HttpPost("{id:int}/cancel")]
    [Authorize(Policy = Policies.OrderCancel)]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken) =>
        this.ToActionResult(await orderService.CancelAsync(id, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken) =>
        this.ToActionResult(await orderService.GetAsync(id, cancellationToken));
}
