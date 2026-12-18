using CatalogOrders.Api.Extensions;
using CatalogOrders.Application.Abstractions.Authorization;
using CatalogOrders.Application.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogOrders.Api.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] CategoryListRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await categoryService.ListAsync(request, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken) =>
        this.ToActionResult(await categoryService.GetAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Policies.CatalogWrite)]
    public async Task<IActionResult> Create(SaveCategoryRequest request, CancellationToken cancellationToken) =>
        this.ToCreatedResult(
            await categoryService.CreateAsync(request, cancellationToken),
            category => $"/api/categories/{category.Id}");

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.CatalogWrite)]
    public async Task<IActionResult> Update(
        int id,
        SaveCategoryRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await categoryService.UpdateAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/activate")]
    [Authorize(Policy = Policies.CatalogWrite)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken) =>
        this.ToNoContentResult(await categoryService.ActivateAsync(id, cancellationToken));

    [HttpPost("{id:int}/deactivate")]
    [Authorize(Policy = Policies.CatalogWrite)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken) =>
        this.ToNoContentResult(await categoryService.DeactivateAsync(id, cancellationToken));
}
