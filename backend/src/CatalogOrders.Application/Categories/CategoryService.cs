using System.Linq.Expressions;
using CatalogOrders.Application.Abstractions.Persistence;
using CatalogOrders.Application.Abstractions.Results;
using CatalogOrders.Application.Common.Pagination;
using CatalogOrders.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CatalogOrders.Application.Categories;

public interface ICategoryService
{
    Task<Result<PagedResult<CategoryDto>>> ListAsync(CategoryListRequest request, CancellationToken cancellationToken);
    Task<Result<CategoryDto>> GetAsync(int id, CancellationToken cancellationToken);
    Task<Result<CategoryDto>> CreateAsync(SaveCategoryRequest request, CancellationToken cancellationToken);
    Task<Result<CategoryDto>> UpdateAsync(int id, SaveCategoryRequest request, CancellationToken cancellationToken);
    Task<Result<Unit>> ActivateAsync(int id, CancellationToken cancellationToken);
    Task<Result<Unit>> DeactivateAsync(int id, CancellationToken cancellationToken);
}

public sealed class CategoryService(IApplicationDbContext db) : ICategoryService
{
    private static readonly Expression<Func<Category, CategoryDto>> ToDto = category => new CategoryDto(
        category.Id,
        category.Name,
        category.IsActive,
        category.Products.Count(product => product.IsActive));

    public async Task<Result<PagedResult<CategoryDto>>> ListAsync(
        CategoryListRequest request,
        CancellationToken cancellationToken)
    {
        var query = db.Categories.AsNoTracking();

        // Case-insensitive through the database collation.
        if (!string.IsNullOrWhiteSpace(request.Name))
            query = query.Where(c => c.Name.Contains(request.Name));

        if (request.IsActive is not null)
            query = query.Where(c => c.IsActive == request.IsActive);

        var page = await query
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(ToDto)
            .ToPagedResultAsync(request, cancellationToken);

        return Result<PagedResult<CategoryDto>>.Success(page);
    }

    public async Task<Result<CategoryDto>> GetAsync(int id, CancellationToken cancellationToken)
    {
        var category = await db.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(ToDto)
            .FirstOrDefaultAsync(cancellationToken);

        return category is null ? CategoryErrors.NotFound() : Result<CategoryDto>.Success(category);
    }

    public async Task<Result<CategoryDto>> CreateAsync(
        SaveCategoryRequest request,
        CancellationToken cancellationToken)
    {
        if (await db.Categories.AnyAsync(c => c.Name == request.Name, cancellationToken))
            return CategoryErrors.DuplicateName(request.Name);

        var category = new Category { Name = request.Name };
        db.Categories.Add(category);

        var saved = await db.SaveAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Translate(saved.Error!, request.Name);

        return Result<CategoryDto>.Success(new CategoryDto(category.Id, category.Name, category.IsActive, 0));
    }

    public async Task<Result<CategoryDto>> UpdateAsync(
        int id,
        SaveCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
            return CategoryErrors.NotFound();

        if (await db.Categories.AnyAsync(c => c.Id != id && c.Name == request.Name, cancellationToken))
            return CategoryErrors.DuplicateName(request.Name);

        category.Name = request.Name;

        var saved = await db.SaveAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Translate(saved.Error!, request.Name);

        return await GetAsync(id, cancellationToken);
    }

    public async Task<Result<Unit>> ActivateAsync(int id, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
            return CategoryErrors.NotFound();

        if (category.IsActive)
            return Result<Unit>.Success(Unit.Value);

        category.IsActive = true;
        return await db.SaveAsync(cancellationToken);
    }

    public async Task<Result<Unit>> DeactivateAsync(int id, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
            return CategoryErrors.NotFound();

        if (!category.IsActive)
            return Result<Unit>.Success(Unit.Value);

        // D11: a category with active products cannot be deactivated (no cascade).
        var activeProducts = await db.Products.CountAsync(p => p.CategoryId == id && p.IsActive, cancellationToken);
        if (activeProducts > 0)
            return CategoryErrors.HasActiveProducts(activeProducts);

        category.IsActive = false;
        return await db.SaveAsync(cancellationToken);
    }

    // Two simultaneous requests can pass the check above; the unique index stops the second one.
    private static Error Translate(Error error, string name) =>
        error.Code == CategoryErrors.DuplicateNameCode ? CategoryErrors.DuplicateName(name) : error;
}
