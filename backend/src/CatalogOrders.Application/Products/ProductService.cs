using CatalogOrders.Application.Abstractions.Persistence;
using CatalogOrders.Application.Abstractions.Results;
using CatalogOrders.Application.Common.Pagination;
using CatalogOrders.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CatalogOrders.Application.Products;

public interface IProductService
{
    Task<Result<PagedResult<ProductListItemDto>>> ListAsync(ProductListRequest request, CancellationToken cancellationToken);
    Task<Result<ProductDetailDto>> GetAsync(int id, CancellationToken cancellationToken);
    Task<Result<ProductDetailDto>> CreateAsync(SaveProductRequest request, CancellationToken cancellationToken);
    Task<Result<ProductDetailDto>> UpdateAsync(int id, SaveProductRequest request, CancellationToken cancellationToken);
    Task<Result<Unit>> ActivateAsync(int id, CancellationToken cancellationToken);
    Task<Result<Unit>> DeactivateAsync(int id, CancellationToken cancellationToken);
}

public sealed class ProductService(IApplicationDbContext db) : IProductService
{
    public async Task<Result<PagedResult<ProductListItemDto>>> ListAsync(
        ProductListRequest request,
        CancellationToken cancellationToken)
    {
        var query = db.Products.AsNoTracking();

        // Case-insensitive through the database collation.
        if (!string.IsNullOrWhiteSpace(request.Name))
            query = query.Where(p => p.Name.Contains(request.Name));

        if (request.CategoryId is not null)
            query = query.Where(p => p.CategoryId == request.CategoryId);

        if (request.IsActive is not null)
            query = query.Where(p => p.IsActive == request.IsActive);

        if (request.InStock == true)
            query = query.Where(p => p.Stock > 0);

        var page = await query
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .Select(p => new ProductListItemDto(
                p.Id, p.Name, p.Price, p.Stock, p.CategoryId, p.Category.Name, p.IsActive))
            .ToPagedResultAsync(request, cancellationToken);

        return Result<PagedResult<ProductListItemDto>>.Success(page);
    }

    public async Task<Result<ProductDetailDto>> GetAsync(int id, CancellationToken cancellationToken)
    {
        var product = await db.Products
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProductDetailDto(
                p.Id, p.Name, p.Description, p.Price, p.Stock, p.CategoryId, p.Category.Name, p.IsActive,
                p.CreatedAt, p.CreatedBy, p.UpdatedAt, p.UpdatedBy))
            .FirstOrDefaultAsync(cancellationToken);

        return product is null ? ProductErrors.NotFound() : Result<ProductDetailDto>.Success(product);
    }

    public async Task<Result<ProductDetailDto>> CreateAsync(
        SaveProductRequest request,
        CancellationToken cancellationToken)
    {
        var category = await FindCategoryAsync(request.CategoryId!.Value, cancellationToken);
        if (category is null)
            return ProductErrors.CategoryNotFound();

        // D11: no new products in an inactive category.
        if (!category.IsActive)
            return ProductErrors.CategoryInactive(category.Name);

        var product = new Product();
        Apply(product, request);
        db.Products.Add(product);

        var saved = await db.SaveAsync(cancellationToken);
        if (!saved.IsSuccess)
            return saved.Error!;

        return await GetAsync(product.Id, cancellationToken);
    }

    public async Task<Result<ProductDetailDto>> UpdateAsync(
        int id,
        SaveProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
            return ProductErrors.NotFound();

        var category = await FindCategoryAsync(request.CategoryId!.Value, cancellationToken);
        if (category is null)
            return ProductErrors.CategoryNotFound();

        // D11: an active product cannot be in an inactive category. Editing an inactive one is allowed.
        if (!category.IsActive && product.IsActive)
            return ProductErrors.CategoryInactive(category.Name);

        // Stock is set as an absolute value: a concurrent order can be overwritten.
        // Accepted technical debt (optimistic concurrency with rowversion).
        Apply(product, request);

        var saved = await db.SaveAsync(cancellationToken);
        if (!saved.IsSuccess)
            return saved.Error!;

        return await GetAsync(id, cancellationToken);
    }

    public async Task<Result<Unit>> ActivateAsync(int id, CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
            return ProductErrors.NotFound();

        if (product.IsActive)
            return Result<Unit>.Success(Unit.Value);

        var category = await FindCategoryAsync(product.CategoryId, cancellationToken);
        if (!category!.IsActive)
            return ProductErrors.CategoryInactive(category.Name);

        product.IsActive = true;
        return await db.SaveAsync(cancellationToken);
    }

    public async Task<Result<Unit>> DeactivateAsync(int id, CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
            return ProductErrors.NotFound();

        if (!product.IsActive)
            return Result<Unit>.Success(Unit.Value);

        product.IsActive = false;
        return await db.SaveAsync(cancellationToken);
    }

    private Task<Category?> FindCategoryAsync(int id, CancellationToken cancellationToken) =>
        db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    // The validator guarantees that the numbers have a value.
    private static void Apply(Product product, SaveProductRequest request)
    {
        product.Name = request.Name;
        product.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description;
        product.Price = request.Price!.Value;
        product.Stock = request.Stock!.Value;
        product.CategoryId = request.CategoryId!.Value;
    }
}
