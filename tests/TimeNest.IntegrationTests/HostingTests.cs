using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TimeNest.IntegrationTests;

[Collection("API")]
public sealed class HostingTests(ApiFixture fixture)
{
    [Fact]
    public async Task Spa_routes_and_assets_work_without_swallowing_api_health_or_missing_files()
    {
        var root = Path.Combine(Path.GetTempPath(), "timenest-hosting-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        await File.WriteAllTextAsync(Path.Combine(root, "index.html"), "<html><body>TimeNest SPA</body></html>");
        await File.WriteAllTextAsync(Path.Combine(root, "main-test.js"), "console.log('asset');");
        try
        {
            using var app = fixture.Factory.WithWebHostBuilder(builder => builder.UseWebRoot(root));
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
            foreach (var route in new[] { "/", "/bookings/123", "/account/confirm?code=private", "/notifications" })
            {
                var response = await client.GetAsync(route);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Contains("TimeNest SPA", await response.Content.ReadAsStringAsync());
                Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
            }
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/main-test.js")).StatusCode);
            foreach (var route in new[] { "/api/unknown", "/api", "/health/unknown", "/missing.js", "/appsettings.json", "/.local/mail/test.json" })
            {
                var response = await client.GetAsync(route);
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
                Assert.DoesNotContain("TimeNest SPA", await response.Content.ReadAsStringAsync());
            }
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/notifications")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
        }
        finally { Directory.Delete(root, true); }
    }
}
