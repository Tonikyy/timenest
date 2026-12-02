using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace TimeNest.BrowserTests;

public sealed class LocalDemoTests(BrowserFixture fixture) : IClassFixture<BrowserFixture>
{
    [Theory]
    [InlineData(1280, 900)]
    [InlineData(390, 844)]
    public async Task Owner_registers_publishes_edits_and_removes_an_opening_from_customer_search(int width, int height)
    {
        await using var owner = await fixture.Browser.NewContextAsync(new() { BaseURL = fixture.Origin, ViewportSize = new() { Width = width, Height = height } });
        await using var visitor = await fixture.Browser.NewContextAsync(new() { BaseURL = fixture.Origin, ViewportSize = new() { Width = width, Height = height } });
        // All application requests remain real. Block accidental external navigation/provider calls.
        foreach (var context in new[] { owner, visitor })
            await context.RouteAsync("**/*", route => new Uri(route.Request.Url).GetLeftPart(UriPartial.Authority) == fixture.Origin
                ? route.ContinueAsync() : route.AbortAsync());
        var page = await owner.NewPageAsync();
        var customer = await visitor.NewPageAsync();
        var email = $"browser-{Guid.NewGuid():N}@example.test";
        const string password = "fictional-browser-passphrase";
        await page.GotoAsync("/account/register");
        await page.GetByLabel("Sähköposti", new() { Exact = true }).FillAsync(email);
        await page.GetByLabel("Salasana", new() { Exact = true }).FillAsync(password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Luo TimeNest-tili", Exact = true }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("jatko-ohjeet");
        Assert.True(fixture.Mail.Links.TryGetValue(email, out var confirmation));
        await page.GotoAsync(new Uri(confirmation!).PathAndQuery);
        await page.GetByRole(AriaRole.Button, new() { Name = "Vahvista sähköpostisi", Exact = true }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Sähköposti on vahvistettu");
        await page.GotoAsync("/account/login");
        await page.GetByLabel("Sähköposti", new() { Exact = true }).FillAsync(email);
        await page.GetByLabel("Salasana", new() { Exact = true }).FillAsync(password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Kirjaudu sisään", Exact = true }).ClickAsync();
        await Expect(page.GetByText($"Olet kirjautunut: {email}", new() { Exact = true })).ToBeVisibleAsync();

        await page.GotoAsync("/business");
        await page.GetByLabel("Yrityksen nimi").FillAsync($"Kuvitteellinen selainyritys {width}");
        await page.GetByLabel("Katuosoite").FillAsync("Esimerkkikatu 1");
        await page.GetByLabel("Kaupunki").FillAsync("Helsinki");
        await page.GetByLabel("Leveysaste").FillAsync("60.1699");
        await page.GetByLabel("Pituusaste").FillAsync("24.9384");
        await page.GetByRole(AriaRole.Button, new() { Name = "Tallenna profiili" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Yritysprofiili on tallennettu.");
        var menu = page.GetByRole(AriaRole.Button, new() { Name = "Valikko", Exact = true });
        if (await menu.IsVisibleAsync()) await menu.ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Omat ajat", Exact = true }).ClickAsync();
        var title = $"Selainkoe {width}";
        await page.GetByLabel("Palvelun nimi").FillAsync(title);
        await page.GetByLabel("Kuvaus", new() { Exact = true }).FillAsync("Kuvitteellinen testiaika, ei oikea palvelu.");
        await page.GetByLabel("Palveluluokka").SelectOptionAsync("hair");
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Helsinki");
        var date = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).AddDays(7).ToString("yyyy-MM-dd");
        await page.GetByLabel("Päivä", new() { Exact = true }).FillAsync(date);
        await page.GetByLabel("Alkamisaika (Suomen aikaa)").FillAsync("12:00");
        await page.GetByLabel("Kesto (minuuttia)").FillAsync("45");
        await page.GetByLabel("Hinta (€)").FillAsync("45,00");
        await page.GetByRole(AriaRole.Button, new() { Name = "Julkaise esittelyaika", Exact = true }).ClickAsync();
        var managed = page.GetByRole(AriaRole.Article).Filter(new() { HasText = title });
        await Expect(managed.GetByRole(AriaRole.Heading, new() { Name = title, Exact = true })).ToBeVisibleAsync();
        await managed.GetByRole(AriaRole.Button, new() { Name = "Muokkaa", Exact = true }).ClickAsync();
        title += " muokattu";
        await page.GetByLabel("Palvelun nimi").FillAsync(title);
        await page.GetByRole(AriaRole.Button, new() { Name = "Tallenna muutokset", Exact = true }).ClickAsync();
        await Expect(managed.GetByRole(AriaRole.Heading, new() { Name = title, Exact = true })).ToBeVisibleAsync();

        await customer.GotoAsync("/");
        await customer.GetByLabel("Milloin?").FillAsync(date);
        await customer.GetByRole(AriaRole.Button, new() { Name = "Etsi aikoja", Exact = true }).ClickAsync();
        var card = customer.GetByRole(AriaRole.Article).Filter(new() { HasText = title });
        await Expect(card).ToBeVisibleAsync();
        Assert.True(await customer.EvaluateAsync<bool>("document.documentElement.scrollWidth <= window.innerWidth"), "Discovery must fit the viewport.");
        await card.GetByRole(AriaRole.Button, new() { Name = "Näytä tiedot", Exact = false }).ClickAsync();
        await customer.GetByRole(AriaRole.Button, new() { Name = "Varaa esittelyaika", Exact = true }).ClickAsync();
        await Expect(customer.GetByRole(AriaRole.Alert)).ToContainTextAsync("Kirjaudu sisään");
        await customer.GetByRole(AriaRole.Button, new() { Name = "Sulje tiedot", Exact = true }).ClickAsync();
        await customer.GotoAsync("/business/vacancies");
        await Expect(customer.GetByRole(AriaRole.Link, new() { Name = "Kirjaudu sisään", Exact = true })).ToBeVisibleAsync();
        await Expect(customer.GetByLabel("Palvelun nimi")).ToHaveCountAsync(0);

        await managed.GetByRole(AriaRole.Button, new() { Name = "Peru aika", Exact = true }).ClickAsync();
        await managed.GetByRole(AriaRole.Button, new() { Name = "Vahvista peruminen", Exact = true }).ClickAsync();
        await Expect(managed.GetByRole(AriaRole.Button, new() { Name = "Peru aika", Exact = true })).ToHaveCountAsync(0);
        await Expect(managed).ToContainTextAsync("Peruttu");
        var searchResponse = await customer.RunAndWaitForResponseAsync(
            () => customer.GotoAsync("/"),
            response => new Uri(response.Url).AbsolutePath == "/api/vacancies");
        Assert.Equal(200, searchResponse.Status);
        await Expect(customer.GetByRole(AriaRole.Button, new() { Name = "Etsi aikoja", Exact = true })).ToBeEnabledAsync();
        await Expect(customer.GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
        await Expect(customer.GetByRole(AriaRole.Article).Filter(new() { HasText = title })).ToHaveCountAsync(0);
        await page.GotoAsync("/account");
        await page.GetByRole(AriaRole.Button, new() { Name = "Kirjaudu ulos", Exact = true }).ClickAsync();
        await Expect(page.GetByText("Kirjaudu sisään tai luo tili jatkaaksesi.", new() { Exact = true })).ToBeVisibleAsync();
    }
}
