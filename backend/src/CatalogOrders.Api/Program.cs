using CatalogOrders.Api.Authentication;
using CatalogOrders.Api.Authorization;
using CatalogOrders.Api.ExceptionHandling;
using CatalogOrders.Api.Health;
using CatalogOrders.Api.Middleware;
using CatalogOrders.Api.Validation;
using CatalogOrders.Application;
using CatalogOrders.Application.Abstractions.Authentication;
using CatalogOrders.Application.Abstractions.Results;
using CatalogOrders.Infrastructure;
using CatalogOrders.Infrastructure.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);

builder.Services
    .AddControllers(options =>
    {
        options.Filters.Add<ValidationFilter>();
        // Missing values are reported by FluentValidation, with its own messages.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // Binding errors (malformed JSON, wrong types) use the same 400 shape and camelCase keys.
        options.InvalidModelStateResponseFactory = context =>
        {
            var fields = context.ModelState
                .Where(entry => entry.Value is { Errors.Count: > 0 })
                .ToDictionary(
                    entry => FieldPath.ToCamelCase(entry.Key),
                    entry => entry.Value!.Errors
                        .Select(_ => "Valor no válido o faltante.")
                        .Distinct()
                        .ToArray());

            return CatalogOrders.Api.Extensions.ResultExtensions.ToProblem(Error.Validation(fields));
        };
    });

// Also covers the empty 401 and 403 responses (see UseStatusCodePages).
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    var (title, code) = context.ProblemDetails.Status switch
    {
        StatusCodes.Status401Unauthorized => ("Debes iniciar sesión.", "auth.unauthorized"),
        StatusCodes.Status403Forbidden => ("No tienes permiso para esta operación.", "auth.forbidden"),
        _ => (null, null)
    };

    if (title is null)
        return;

    context.ProblemDetails.Title = title;
    context.ProblemDetails.Extensions["code"] = code;
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml"));

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Pega solo el token."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            []
        }
    });
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorizationPolicies();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<ICorrelationIdAccessor, HttpCorrelationIdAccessor>();

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Docker"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

public partial class Program;
