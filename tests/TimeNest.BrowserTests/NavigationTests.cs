using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace TimeNest.BrowserTests;

public sealed class NavigationTests(BrowserFixture fixture) : IClassFixture<BrowserFixture>
{
    [Theory]
    [InlineData(1280, 900)]
    [InlineData(320, 844)]
    public async Task Keyboard_navigation_announces_the_page_and_can_bypass_repeated_links(int width, int height)
    {
        await using var context = await fixture.Browser.NewContextAsync(new()
        {
            BaseURL = fixture.Origin, ViewportSize = new() { Width = width, Height = height }
        });
        await context.RouteAsync("**/*", route => new Uri(route.Request.Url).GetLeftPart(UriPartial.Authority) == fixture.Origin
            ? route.ContinueAsync() : route.AbortAsync());
        var page = await context.NewPageAsync();
        await page.GotoAsync("/account");
        await Expect(page).ToHaveTitleAsync("Oma tili | TimeNest");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeFocusedAsync();
        var header = page.GetByRole(AriaRole.Banner);
        await Expect(header.Locator("img")).ToHaveAttributeAsync("src", "images/logo.svg");
        var menu = header.GetByRole(AriaRole.Button, new() { Name = "Valikko" });
        if (await menu.IsVisibleAsync())
        {
            await menu.PressAsync("Enter");
            await Expect(menu).ToHaveAttributeAsync("aria-expanded", "true");
            await header.GetByRole(AriaRole.Link, new() { Name = "Oma tili" }).PressAsync("Escape");
            await Expect(menu).ToBeFocusedAsync();
            await Expect(menu).ToHaveAttributeAsync("aria-expanded", "false");
            await page.GetByRole(AriaRole.Heading, new() { Level = 1 }).FocusAsync();
        }
        var skip = page.GetByRole(AriaRole.Link, new() { Name = "Siirry sisältöön", Exact = true });
        for (var i = 0; i < 8 && !await skip.EvaluateAsync<bool>("el => el === document.activeElement"); i++)
            await page.Keyboard.PressAsync("Shift+Tab");
        await Expect(skip).ToBeFocusedAsync();
        Assert.True(await skip.EvaluateAsync<bool>("el => el.getBoundingClientRect().top >= 0"));
        await page.Keyboard.PressAsync("Enter");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeFocusedAsync();
        Assert.Equal("/account", new Uri(page.Url).AbsolutePath);

        await page.Keyboard.PressAsync("Tab");
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Kirjaudu", Exact = true })).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");
        await Expect(page).ToHaveTitleAsync("Kirjaudu sisään | TimeNest");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Kirjaudu sisään", Exact = true })).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Tab");
        await Expect(page.GetByLabel("Sähköposti", new() { Exact = true })).ToBeFocusedAsync();

        await page.GetByRole(AriaRole.Link, new() { Name = "Luo tili", Exact = true }).ClickAsync();
        await Expect(page).ToHaveTitleAsync("Luo TimeNest-tili | TimeNest");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeFocusedAsync();
        await page.GoBackAsync();
        await Expect(page).ToHaveTitleAsync("Kirjaudu sisään | TimeNest");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeFocusedAsync();

        // Query-only navigation must not pull focus out of a field in the same component.
        await page.GetByLabel("Sähköposti", new() { Exact = true }).FocusAsync();
        await page.EvaluateAsync("const url = new URL(location.href); url.search = '?walkthrough=1'; history.pushState({}, '', url); window.dispatchEvent(new PopStateEvent('popstate'));");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Expect(page.GetByLabel("Sähköposti", new() { Exact = true })).ToBeFocusedAsync();
    }
}
