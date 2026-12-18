using CatalogOrders.Application.Orders;
using CatalogOrders.Infrastructure.OrderProcessing;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace CatalogOrders.IntegrationTests;

/// <summary>
/// Starts a real SQL Server in Docker, runs the scripts of db/init/ on it and starts the API in memory
/// against it. The internal order service is replaced by <see cref="OrderService"/>.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private const string DatabaseName = "db_dev_catalogOrders";

    // Random values for each run: nothing secret is written in the repository.
    private readonly string saPassword = NewPassword();
    private readonly string appPassword = NewPassword();
    private readonly string readerPassword = NewPassword();

    private MsSqlContainer? container;
    private WebApplicationFactory<Program>? factory;

    public FakeOrderServiceHandler OrderService { get; } = new();

    public string ConnectionString { get; private set; } = string.Empty;

    public HttpClient CreateClient() =>
        (factory ?? throw new InvalidOperationException("The fixture is not started.")).CreateClient();

    public async Task InitializeAsync() => await StartAsync();

    public async Task DisposeAsync()
    {
        if (factory is not null)
        {
            await factory.DisposeAsync();
        }

        if (container is not null)
        {
            await container.DisposeAsync();
        }
    }

    private async Task StartAsync()
    {
        container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest") // the same image as docker-compose.yml
            .WithPassword(saPassword)
            .WithBindMount(FindInitFolder().FullName, "/init", AccessMode.ReadOnly) // like ./db/init:/init:ro of the compose
            // What run.sh reads. Inside the container SQL Server is "localhost".
            .WithEnvironment("SQLCMDPASSWORD", saPassword)
            .WithEnvironment("APP_DB_PASSWORD", appPassword)
            .WithEnvironment("READER_DB_PASSWORD", readerPassword)
            .WithEnvironment("DB_HOST", "localhost")
            .Build();

        await container.StartAsync();
        await RunInitScriptsAsync(container);

        ConnectionString = new SqlConnectionStringBuilder(container.GetConnectionString())
        {
            InitialCatalog = DatabaseName,
            UserID = "catalog_app",
            Password = appPassword,
            TrustServerCertificate = true,
        }.ConnectionString;

        var apiKey = NewPassword() + NewPassword(); // 64 characters; the API asks for 32 or more
        var jwtKey = NewPassword() + NewPassword();

        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            // "Testing" is not Development: the user-secrets of the developer are not loaded.
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:CatalogDb", ConnectionString);
            builder.UseSetting("Jwt:Key", jwtKey);
            builder.UseSetting($"{OrderServiceOptions.SectionName}:BaseUrl", "http://order-service.test");
            builder.UseSetting($"{OrderServiceOptions.SectionName}:ApiKey", apiKey);

            builder.ConfigureTestServices(services =>
                services
                    .AddHttpClient<IOrderProcessingClient, OrderProcessingClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => OrderService));
        });
    }

    private static async Task RunInitScriptsAsync(MsSqlContainer container)
    {
        var result = await container.ExecAsync(["/bin/bash", "/init/run.sh"]);

        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"db/init/run.sh failed with exit code {result.ExitCode}.{Environment.NewLine}" +
                $"{result.Stdout}{Environment.NewLine}{result.Stderr}");
        }
    }

    /// <summary>
    /// Looks for db/init going up from the folder of the tests and, if the build output is somewhere else,
    /// from the folder of this source file.
    /// </summary>
    private static DirectoryInfo FindInitFolder([System.Runtime.CompilerServices.CallerFilePath] string sourceFile = "")
    {
        foreach (var start in new[] { AppContext.BaseDirectory, Path.GetDirectoryName(sourceFile) })
        {
            for (var dir = start is null ? null : new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            {
                var candidate = new DirectoryInfo(Path.Combine(dir.FullName, "db", "init"));
                if (candidate.Exists)
                {
                    return candidate;
                }
            }
        }

        throw new DirectoryNotFoundException("db/init was not found above " + AppContext.BaseDirectory);
    }

    // Upper and lower case letters and digits: enough for the password policy of SQL Server.
    private static string NewPassword() => "Aa1" + Guid.NewGuid().ToString("N");
}
