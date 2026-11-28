using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Testcontainers.MsSql;
using TimeNest.Api.Data;
using TimeNest.Api.Features.Accounts;
using TimeNest.Api.Features.Vacancies;

namespace TimeNest.BrowserTests;

public sealed class BrowserFixture : IAsyncLifetime
{
    private readonly MsSqlContainer database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
    private WebApplicationFactory<Program>? factory;
    private IPlaywright? playwright;
    public IBrowser Browser { get; private set; } = null!;
    public string Origin { get; private set; } = "";
    public BrowserMailbox Mail { get; } = new();

    public async Task InitializeAsync()
    {
        try
        {
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (root is not null && !File.Exists(Path.Combine(root.FullName, "TimeNest.slnx"))) root = root.Parent;
            var webRoot = Path.Combine(root?.FullName ?? throw new InvalidOperationException("Repository root not found."), "web", "dist", "web", "browser");
            if (!File.Exists(Path.Combine(webRoot, "index.html"))) throw new InvalidOperationException("Build the frontend first: npm --prefix web run build");
            await database.StartAsync();
            var connectionString = new SqlConnectionStringBuilder(database.GetConnectionString());
            await using (var connection = new SqlConnection(connectionString.ConnectionString))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = "CREATE DATABASE TimeNestBrowser; ALTER DATABASE TimeNestBrowser SET READ_COMMITTED_SNAPSHOT ON;";
                await command.ExecuteNonQueryAsync();
            }
            connectionString.InitialCatalog = "TimeNestBrowser";
            factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing").UseWebRoot(webRoot).UseUrls("http://127.0.0.1:0");
                builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:TimeNest"] = connectionString.ConnectionString,
                    ["Stripe:SecretKey"] = "", ["Stripe:WebhookSecret"] = "",
                    ["Accounts:PublicOrigin"] = "http://localhost",
                    ["Logging:LogLevel:Default"] = "Warning"
                }));
                builder.ConfigureServices(services => services.AddSingleton<IAccountEmail>(Mail));
            });
            factory.UseKestrel(0);
            using var client = factory.CreateClient();
            Origin = client.BaseAddress!.GetLeftPart(UriPartial.Authority);
            await using var scope = factory.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<TimeNestDbContext>();
            await context.Database.MigrateAsync();
            context.ServiceTypes.Add(new ServiceType { Id = "hair", Name = "Hiukset" });
            await context.SaveChangesAsync();
            playwright = await Playwright.CreateAsync();
            Browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null) await Browser.DisposeAsync();
        playwright?.Dispose();
        if (factory is not null) await factory.DisposeAsync();
        await database.DisposeAsync();
    }
}

// Deliver genuine Identity verification/reset tokens in memory; never send real email.
public sealed class BrowserMailbox : IAccountEmail
{
    public bool IsAvailable => true;
    public ConcurrentDictionary<string, string> Links { get; } = new();
    public Task SendAsync(string recipient, string subject, string link, CancellationToken cancellationToken)
    {
        Links[recipient] = link;
        return Task.CompletedTask;
    }
}
