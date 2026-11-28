using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TimeNest.Api.Data;
using TimeNest.Api.Features.Vacancies;

namespace TimeNest.IntegrationTests;

// A separate fixture keeps sample openings out of the discovery tests' shared database.
public sealed class DemoDataTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Reseeding_replenishes_only_expired_unowned_samples_and_preserves_existing_rows()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<TimeNestDbContext>();
        var original = await database.Vacancies.AsNoTracking().ToDictionaryAsync(slot => slot.Id, slot => slot.Version);
        var clock = new DemoClock(ApiFixture.Now);
        await DemoData.SeedAsync(database, clock);
        var sampleIds = await database.Businesses.Where(b => b.Name == "Studio Hohde" || b.Name == "Hetki Hieronta" ||
            b.Name == "Kauneushuone Lumi" || b.Name == "Oma Hetki").Select(b => b.Id).ToListAsync();
        Assert.Equal(4, sampleIds.Count);
        Assert.Equal(4, await database.ServiceTypes.CountAsync());
        Assert.Equal(8, await database.Vacancies.CountAsync(slot => sampleIds.Contains(slot.BusinessId)));

        var samples = await database.Vacancies.Where(slot => sampleIds.Contains(slot.BusinessId)).ToListAsync();
        samples[0].Status = VacancyStatus.Cancelled;
        samples[0].CancelledAt = clock.GetUtcNow();
        samples[1].Status = VacancyStatus.Held;
        samples[2].Status = VacancyStatus.Booked;
        await database.SaveChangesAsync();
        var preserved = await database.Vacancies.AsNoTracking().ToDictionaryAsync(slot => slot.Id, slot => slot.Version);
        await DemoData.SeedAsync(database, clock);
        Assert.Equal(preserved.Count, await database.Vacancies.CountAsync());

        clock.Now = ApiFixture.Now.AddDays(10);
        await DemoData.SeedAsync(database, clock);
        var refreshed = await database.Vacancies.AsNoTracking().ToListAsync();
        Assert.Equal(preserved.Count + 8, refreshed.Count);
        foreach (var slot in refreshed.Where(slot => preserved.ContainsKey(slot.Id)))
            Assert.Equal(preserved[slot.Id], slot.Version);
        foreach (var slot in refreshed.Where(slot => original.ContainsKey(slot.Id)))
            Assert.Equal(original[slot.Id], slot.Version);
        Assert.All(refreshed.Where(slot => !preserved.ContainsKey(slot.Id)), slot => Assert.True(slot.StartsAt > clock.Now));

        var user = new IdentityUser { Id = Guid.NewGuid().ToString(), UserName = "seed-owner@example.test" };
        database.Users.Add(user);
        var claimed = await database.Businesses.SingleAsync(b => b.Id == sampleIds[0]);
        claimed.OwnerId = user.Id;
        var nonDemo = await database.Businesses.SingleAsync(b => b.Id == sampleIds[1]);
        nonDemo.IsDemo = false;
        await database.SaveChangesAsync();
        var protectedIds = new[] { claimed.Id, nonDemo.Id };
        var before = await database.Vacancies.CountAsync(slot => protectedIds.Contains(slot.BusinessId));
        clock.Now = ApiFixture.Now.AddDays(20);
        await DemoData.SeedAsync(database, clock);
        Assert.Equal(before, await database.Vacancies.CountAsync(slot => protectedIds.Contains(slot.BusinessId)));
        Assert.Equal(4, await database.Vacancies.CountAsync(slot => slot.StartsAt > clock.Now && sampleIds.Contains(slot.BusinessId)));
    }

    private sealed class DemoClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
