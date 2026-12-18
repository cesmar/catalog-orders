using CatalogOrders.Api.Extensions;
using CatalogOrders.Application.Abstractions.Authorization;
using CatalogOrders.Application.Common.Pagination;
using CatalogOrders.Application.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogOrders.Api.Controllers;

/// <summary>Órdenes.</summary>
[ApiController]
[Route("api/orders")]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    /// <summary>Historial de órdenes, de la más reciente a la más antigua.</summary>
    /// <remarks>
    /// <c>dateFrom</c> y <c>dateTo</c> son días (<c>yyyy-MM-dd</c>) en hora de Lima, ambos inclusivos.
    /// <c>status</c>: 1 = Registrada, 2 = Anulada.
    /// </remarks>
    /// <response code="200">Página de órdenes.</response>
    /// <response code="400">Fechas, estado o paginación no válidos.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<OrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] OrderQuery query, CancellationToken cancellationToken) =>
        this.ToActionResult(await orderService.ListAsync(query, cancellationToken));

    /// <summary>Registra una orden (Admin y Operador).</summary>
    /// <remarks>
    /// El servicio interno valida la orden y calcula los importes. Al registrarla se descuenta el stock.
    /// Los errores de estructura devuelven 400; los de stock o producto no disponible, 409 con el detalle
    /// por producto en <c>errors</c>.
    /// </remarks>
    /// <response code="201">Orden registrada.</response>
    /// <response code="400">La orden tiene errores de formato.</response>
    /// <response code="403">El usuario no puede registrar órdenes.</response>
    /// <response code="409">Producto inexistente, inactivo o sin stock suficiente.</response>
    /// <response code="503">El servicio de procesamiento de órdenes no está disponible.</response>
    [HttpPost]
    [Authorize(Policy = Policies.OrderWrite)]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Create(CreateOrderRequest request, CancellationToken cancellationToken) =>
        this.ToCreatedResult(
            await orderService.CreateAsync(request, cancellationToken),
            order => $"/api/orders/{order.Id}");

    /// <summary>Anula una orden registrada y devuelve el stock (solo Admin).</summary>
    /// <response code="200">Orden anulada.</response>
    /// <response code="403">El usuario no es Admin.</response>
    /// <response code="404">No existe.</response>
    /// <response code="409">La orden no está en estado Registrada.</response>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Policy = Policies.OrderCancel)]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken) =>
        this.ToActionResult(await orderService.CancelAsync(id, cancellationToken));

    /// <summary>Detalle de una orden, con los precios guardados al registrarla.</summary>
    /// <response code="200">La orden.</response>
    /// <response code="404">No existe.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken) =>
        this.ToActionResult(await orderService.GetAsync(id, cancellationToken));
}
