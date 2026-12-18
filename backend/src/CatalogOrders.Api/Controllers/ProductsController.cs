using CatalogOrders.Api.Extensions;
using CatalogOrders.Application.Abstractions.Authorization;
using CatalogOrders.Application.Common.Pagination;
using CatalogOrders.Application.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogOrders.Api.Controllers;

/// <summary>Productos.</summary>
[ApiController]
[Route("api/products")]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class ProductsController(IProductService productService) : ControllerBase
{
    /// <summary>Lista productos, ordenados por nombre, con filtros y paginación.</summary>
    /// <remarks><c>inStock=true</c> devuelve solo productos con stock mayor a 0.</remarks>
    /// <response code="200">Página de productos.</response>
    /// <response code="400">Paginación o filtros no válidos.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<ProductListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List(
        [FromQuery] ProductListRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await productService.ListAsync(request, cancellationToken));

    /// <summary>Obtiene el detalle de un producto, con su auditoría.</summary>
    /// <response code="200">El producto.</response>
    /// <response code="404">No existe.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken) =>
        this.ToActionResult(await productService.GetAsync(id, cancellationToken));

    /// <summary>Crea un producto activo (solo Admin).</summary>
    /// <response code="201">Producto creado.</response>
    /// <response code="400">Datos no válidos o categoría inexistente.</response>
    /// <response code="403">El usuario no es Admin.</response>
    /// <response code="409">La categoría está inactiva.</response>
    [HttpPost]
    [Authorize(Policy = Policies.CatalogWrite)]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(SaveProductRequest request, CancellationToken cancellationToken) =>
        this.ToCreatedResult(
            await productService.CreateAsync(request, cancellationToken),
            product => $"/api/products/{product.Id}");

    /// <summary>Edita un producto (solo Admin). El stock se fija con el valor enviado.</summary>
    /// <response code="200">Producto actualizado.</response>
    /// <response code="400">Datos no válidos o categoría inexistente.</response>
    /// <response code="403">El usuario no es Admin.</response>
    /// <response code="404">No existe.</response>
    /// <response code="409">Un producto activo no puede quedar en una categoría inactiva.</response>
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.CatalogWrite)]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id,
        SaveProductRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await productService.UpdateAsync(id, request, cancellationToken));

    /// <summary>Activa un producto (solo Admin). Si ya está activo no cambia nada.</summary>
    /// <response code="204">Producto activo.</response>
    /// <response code="403">El usuario no es Admin.</response>
    /// <response code="404">No existe.</response>
    /// <response code="409">La categoría del producto está inactiva.</response>
    [HttpPost("{id:int}/activate")]
    [Authorize(Policy = Policies.CatalogWrite)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken) =>
        this.ToNoContentResult(await productService.ActivateAsync(id, cancellationToken));

    /// <summary>Desactiva un producto (solo Admin). Si ya está inactivo no cambia nada.</summary>
    /// <response code="204">Producto inactivo.</response>
    /// <response code="403">El usuario no es Admin.</response>
    /// <response code="404">No existe.</response>
    [HttpPost("{id:int}/deactivate")]
    [Authorize(Policy = Policies.CatalogWrite)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken) =>
        this.ToNoContentResult(await productService.DeactivateAsync(id, cancellationToken));
}
