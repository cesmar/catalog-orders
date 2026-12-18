using CatalogOrders.Api.Extensions;
using CatalogOrders.Application.Abstractions.Authorization;
using CatalogOrders.Application.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogOrders.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(IProductService productService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] ProductListRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await productService.ListAsync(request, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken) =>
        this.ToActionResult(await productService.GetAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Policies.CatalogWrite)]
    public async Task<IActionResult> Create(SaveProductRequest request, CancellationToken cancellationToken) =>
        this.ToCreatedResult(
            await productService.CreateAsync(request, cancellationToken),
            product => $"/api/products/{product.Id}");

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.CatalogWrite)]
    public async Task<IActionResult> Update(
        int id,
        SaveProductRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await productService.UpdateAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/activate")]
    [Authorize(Policy = Policies.CatalogWrite)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken) =>
        this.ToNoContentResult(await productService.ActivateAsync(id, cancellationToken));

    [HttpPost("{id:int}/deactivate")]
    [Authorize(Policy = Policies.CatalogWrite)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken) =>
        this.ToNoContentResult(await productService.DeactivateAsync(id, cancellationToken));
}
