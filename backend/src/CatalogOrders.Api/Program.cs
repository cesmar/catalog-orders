using CatalogOrders.Api.ExceptionHandling;
using CatalogOrders.Api.Health;
using CatalogOrders.Api.Middleware;
using CatalogOrders.Api.Validation;
using CatalogOrders.Application;
using CatalogOrders.Application.Abstractions.Results;
using CatalogOrders.Infrastructure;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);

builder.Services
    .AddControllers(options => options.Filters.Add<ValidationFilter>())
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

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Docker"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program;
