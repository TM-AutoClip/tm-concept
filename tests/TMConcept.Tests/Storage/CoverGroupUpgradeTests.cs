using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shouldly;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;

namespace TMConcept.Tests.Storage;

/// <summary>
/// Group audit "kapak" (5 Dec 2026): a file of 0.1.98 (the release before the group, last schema step <c>Version0192Direction</c>) opened by
/// this version goes through the group's step (<c>Version0193</c>: the videos' cover path and cover state) and keeps its data: the made
/// video, its cost lines and total are there, it has no cover asked for (empty path, <see cref="CoverState.None"/>), and a cover with what it
/// paid is written in one go and read back (path, state, a new cost line, the total). The file is stepped down by the step's own Down (no
/// hand SQL).
/// </summary>
public sealed class CoverGroupUpgradeTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task AFileOf0198GetsTheCoverColumnsKeepsItsVideosAndRecordsACover()
    {
        using var h = await StorageHarness.CreatedAsync();
        var profile = new Profile { Name = "Kanal 0.1.98" };
        await new ProfileStore(h.Database).SaveAsync(profile, None);
        var store = new VideoStore(h.Database);
        var video = new VideoRecord
        {
            ProfileId = profile.Id, Title = "Şehrin ışığı", Folder = "Kanal/2026-12-05-1/v1", FileName = "video.mp4", Width = 1080, Height = 1920,
            TotalUsd = 0.25m, CostExact = true,
        };
        await store.AddAsync(video, [new VideoCost { Step = "video-code", Usd = 0.25m, Exact = true }], None);
        var steps = await h.QueryAsync(db => Task.FromResult(db.Database.GetMigrations().ToList()));
        await h.QueryAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync(steps.Single(s => SchemaUpgrader.Name(s) == "Version0192Direction"), None);
            return 0;
        });
        (await h.QueryAsync(async db => (await db.Database.GetAppliedMigrationsAsync(None)).Select(SchemaUpgrader.Name).Last()))
            .ShouldBe("Version0192Direction", "a file of 0.1.98: the cover step's Down dropped its columns");

        h.Vault.Lock();
        await h.Vault.OpenAsync(None);

        (await h.QueryAsync(async db => (await db.Database.GetAppliedMigrationsAsync(None)).ToList())).ShouldBe(steps, "every step, the group's last");
        var kept = (await store.GetAsync(video.Id, None)).ShouldNotBeNull("the made video is kept");
        (kept.Title, kept.TotalUsd, kept.CoverPath, kept.CoverState).ShouldBe(("Şehrin ışığı", 0.25m, string.Empty, CoverState.None),
            "an earlier video has no cover asked for");
        (await store.CostsAsync(video.Id, None)).Count.ShouldBe(1, "its cost line is kept");

        await store.SetCoverAsync(video.Id, "Kanal/2026-12-05-1/v1/cover.jpg", CoverState.Made,
            [new VideoCost { Step = "cover-image", Usd = 0.01m, Exact = true }], None);
        var covered = (await store.GetAsync(video.Id, None)).ShouldNotBeNull();
        (covered.CoverPath, covered.CoverState, covered.TotalUsd, covered.CostExact).ShouldBe(("Kanal/2026-12-05-1/v1/cover.jpg", CoverState.Made, 0.26m, true),
            "the cover and what it paid are written and read back");
        (await store.CostsAsync(video.Id, None)).Select(c => c.Step).ShouldBe(["video-code", "cover-image"], ignoreOrder: true);
    }
}
