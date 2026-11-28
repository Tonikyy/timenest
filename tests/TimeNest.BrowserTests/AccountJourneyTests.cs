using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace TimeNest.BrowserTests;

public sealed class AccountJourneyTests(BrowserFixture fixture) : IClassFixture<BrowserFixture>
{
    [Theory]
    [InlineData(1280, 900)]
    [InlineData(320, 844)]
    public async Task Customer_verifies_email_and_recovers_password_using_real_mailbox_links(int width, int height)
    {
        await using var context = await fixture.Browser.NewContextAsync(new()
        {
            BaseURL = fixture.Origin, ViewportSize = new() { Width = width, Height = height }
        });
        await context.RouteAsync("**/*", route => new Uri(route.Request.Url).GetLeftPart(UriPartial.Authority) == fixture.Origin
            ? route.ContinueAsync() : route.AbortAsync());
        var page = await context.NewPageAsync();
        var email = $"recovery-{Guid.NewGuid():N}@example.test";
        const string password = "fictional-original-passphrase";
        const string replacement = "fictional-replacement-passphrase";

        await page.GotoAsync("/account/register");
        await page.GetByRole(AriaRole.Button, new() { Name = "Luo TimeNest-tili", Exact = true }).ClickAsync();
        var emailInput = page.GetByLabel("Sähköposti", new() { Exact = true });
        var passwordInput = page.GetByLabel("Salasana", new() { Exact = true });
        await Expect(emailInput).ToBeFocusedAsync();
        await Expect(emailInput).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(emailInput).ToHaveAttributeAsync("aria-describedby", "email-error");
        await Expect(page.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();
        await emailInput.FillAsync(email);
        await page.Keyboard.PressAsync("Enter");
        await Expect(passwordInput).ToBeFocusedAsync();
        await passwordInput.FillAsync(password);
        await page.Keyboard.PressAsync("Enter");
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("jatko-ohjeet");

        await page.GetByRole(AriaRole.Link, new() { Name = "Kirjaudu", Exact = true }).ClickAsync();
        await SignIn(page, email, password);
        await Expect(page.GetByRole(AriaRole.Alert)).ToContainTextAsync("vahvista sähköpostisi");
        await page.GetByRole(AriaRole.Link, new() { Name = "Uusi vahvistuslinkki", Exact = true }).ClickAsync();
        await page.GetByLabel("Sähköposti", new() { Exact = true }).FillAsync(email);
        await page.Keyboard.PressAsync("Enter");
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("jatko-ohjeet");
        Assert.True(fixture.Mail.Links.TryGetValue(email, out var confirmation));
        await FollowPrivateLink(page, confirmation!);
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Vahvista sähköpostisi", Exact = true })).ToBeVisibleAsync();
        Assert.True(new Uri(page.Url).Query.Length == 0, "Verification tokens must leave the address bar.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Vahvista sähköpostisi", Exact = true }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Sähköposti on vahvistettu");
        await page.GetByRole(AriaRole.Link, new() { Name = "Kirjaudu", Exact = true }).ClickAsync();
        await SignIn(page, email, password);
        await Expect(page.GetByText($"Olet kirjautunut: {email}", new() { Exact = true })).ToBeVisibleAsync();

        // Keep an authenticated page open to verify that resetting also revokes its session.
        var previousSession = await context.NewPageAsync();
        await previousSession.GotoAsync("/account");
        await Expect(previousSession.GetByText($"Olet kirjautunut: {email}", new() { Exact = true })).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Unohtuiko salasana?", Exact = true }).ClickAsync();
        await page.GetByLabel("Sähköposti", new() { Exact = true }).FillAsync(email);
        await page.Keyboard.PressAsync("Enter");
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("jatko-ohjeet");
        Assert.True(fixture.Mail.Links.TryGetValue(email, out var reset));
        Assert.NotEqual(confirmation, reset);
        await FollowPrivateLink(page, reset!);
        await Expect(page.GetByLabel("Sähköposti", new() { Exact = true })).ToHaveValueAsync(email);
        Assert.True(new Uri(page.Url).Query.Length == 0, "Reset tokens must leave the address bar.");
        await page.GetByLabel("Salasana", new() { Exact = true }).FillAsync(replacement);
        await page.Keyboard.PressAsync("Enter");
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Salasana on vaihdettu");
        await previousSession.ReloadAsync();
        await Expect(previousSession.GetByText("Kirjaudu sisään tai luo tili jatkaaksesi.", new() { Exact = true })).ToBeVisibleAsync();

        await FollowPrivateLink(page, reset!);
        await page.GetByLabel("Salasana", new() { Exact = true }).FillAsync("another-fictional-passphrase");
        await page.Keyboard.PressAsync("Enter");
        await Expect(page.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Status)).ToHaveCountAsync(0);
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Unohtuiko salasana?", Exact = true })).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Kirjaudu", Exact = true }).ClickAsync();
        await SignIn(page, email, password);
        await Expect(page.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();
        await SignIn(page, email, replacement);
        await Expect(page.GetByText($"Olet kirjautunut: {email}", new() { Exact = true })).ToBeVisibleAsync();
        Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= window.innerWidth"), "Account content must fit the viewport.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Kirjaudu ulos", Exact = true }).ClickAsync();
        await Expect(page.GetByText("Kirjaudu sisään tai luo tili jatkaaksesi.", new() { Exact = true })).ToBeVisibleAsync();
    }

    private static async Task SignIn(IPage page, string email, string password)
    {
        await page.GetByLabel("Sähköposti", new() { Exact = true }).FillAsync(email);
        await page.GetByLabel("Salasana", new() { Exact = true }).FillAsync(password);
        await page.Keyboard.PressAsync("Enter");
    }

    private static async Task FollowPrivateLink(IPage page, string link)
    {
        // Do not include bearer links in test failure output or CI artifacts.
        try { await page.GotoAsync(new Uri(link).PathAndQuery); }
        catch (PlaywrightException) { throw new InvalidOperationException("Account email link navigation failed."); }
    }
}
