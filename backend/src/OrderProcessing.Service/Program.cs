using CatalogOrders.Contracts.Http;
using Microsoft.OpenApi.Models;
using OrderProcessing.Service.Middleware;
using OrderProcessing.Service.Orders;
using OrderProcessing.Service.Products;
using OrderProcessing.Service.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);

// The service does not start without a valid API key.
builder.Services.AddOptions<InternalApiOptions>()
    .BindConfiguration(InternalApiOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

var readerConnectionString = builder.Configuration.GetConnectionString("CatalogReader")
    ?? throw new InvalidOperationException(
        "Falta la cadena de conexión 'CatalogReader'. " +
        "Configúrala con user-secrets o con la variable de entorno ConnectionStrings__CatalogReader.");

builder.Services.AddSingleton<IProductSnapshotReader>(new DapperProductSnapshotReader(readerConnectionString));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = InternalApi.ApiKeyHeader,
        Description = "API key compartida con la API principal."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "ApiKey" }
            },
            []
        }
    });
});
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Docker"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapHealthChecks("/health");
app.MapOrderEndpoints();

app.Run();

public partial class Program;
