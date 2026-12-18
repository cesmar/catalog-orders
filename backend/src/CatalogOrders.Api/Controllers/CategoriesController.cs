using CatalogOrders.Api.Extensions;
using CatalogOrders.Application.Abstractions.Authorization;
using CatalogOrders.Application.Categories;
using CatalogOrders.Application.Common.Pagination;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogOrders.Api.Controllers;

/// <summary>Categorías de productos.</summary>
[ApiController]
[Route("api/categories")]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    /// <summary>Lista categorías, ordenadas por nombre, con filtros y paginación.</summary>
    /// <response code="200">Página de categorías.</response>
    /// <response code="400">Paginación o filtros no válidos.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<CategoryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List(
        [FromQuery] CategoryListRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await categoryService.ListAsync(request, cancellationToken));

    /// <summary>Obtiene una categoría.</summary>
    /// <response code="200">La categoría.</response>
    /// <response code="404">No existe.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken) =>
        this.ToActionResult(await categoryService.GetAsync(id, cancellationToken));

    /// <summary>Crea una categoría activa (solo Admin).</summary>
    /// <response code="201">Categoría creada.</response>
    /// <response code="400">Nombre no válido.</response>
    /// <response code="403">El usuario no es Admin.</response>
    /// <response code="409">Ya existe una categoría con ese nombre.</response>
    [HttpPost]
    [Authorize(Policy = Policies.CatalogWrite)]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(SaveCategoryRequest request, CancellationToken cancellationToken) =>
        this.ToCreatedResult(
            await categoryService.CreateAsync(request, cancellationToken),
            category => $"/api/categories/{category.Id}");

    /// <summary>Edita una categoría (solo Admin).</summary>
    /// <response code="200">Categoría actualizada.</response>
    /// <response code="400">Nombre no válido.</response>
    /// <response code="403">El usuario no es Admin.</response>
    /// <response code="404">No existe.</response>
    /// <response code="409">Ya existe una categoría con ese nombre.</response>
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.CatalogWrite)]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id,
        SaveCategoryRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await categoryService.UpdateAsync(id, request, cancellationToken));

    /// <summary>Activa una categoría (solo Admin). Si ya está activa no cambia nada.</summary>
    /// <response code="204">Categoría activa.</response>
    /// <response code="403">El usuario no es Admin.</response>
    /// <response code="404">No existe.</response>
    [HttpPost("{id:int}/activate")]
    [Authorize(Policy = Policies.CatalogWrite)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken) =>
        this.ToNoContentResult(await categoryService.ActivateAsync(id, cancellationToken));

    /// <summary>Desactiva una categoría (solo Admin). Si ya está inactiva no cambia nada.</summary>
    /// <response code="204">Categoría inactiva.</response>
    /// <response code="403">El usuario no es Admin.</response>
    /// <response code="404">No existe.</response>
    /// <response code="409">La categoría tiene productos activos.</response>
    [HttpPost("{id:int}/deactivate")]
    [Authorize(Policy = Policies.CatalogWrite)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken) =>
        this.ToNoContentResult(await categoryService.DeactivateAsync(id, cancellationToken));
}
