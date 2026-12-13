using Ck3ModManager.Core;

namespace Ck3ModManager.Infrastructure.Tests;

public sealed class SteamRootDiscoveryTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), $"ck3-steam-root-{Guid.NewGuid():N}");

    [Fact]
    public void RequiresSteamAppsDirectory()
    {
        Directory.CreateDirectory(root);
        Assert.False(SteamGameLocator.LooksLikeSteamRoot(root));

        Directory.CreateDirectory(Path.Combine(root, "steamapps"));
        Assert.True(SteamGameLocator.LooksLikeSteamRoot(root));
    }

    [Fact]
    public void FindLibrariesScansOnlyValidRootsButWatchesBoth()
    {
        var fake = Path.Combine(root, "fake");
        var real = Path.Combine(root, "real");
        Directory.CreateDirectory(fake);
        Directory.CreateDirectory(Path.Combine(real, "steamapps"));

        var game = new GameDefinition("test-game", 900001, "Test", "Test", "Test", "Test") { IsDiscovered = true };
        var locator = new SteamGameLocator(game, [fake, real]);
        var (libraries, knownLibraries, knownRoots) = locator.FindLibraries(null, [], TestContext.Current.CancellationToken);

        Assert.Equal(new[] { real }, libraries);
        Assert.Contains(fake, knownLibraries);
        Assert.Contains(fake, knownRoots);
        Assert.Contains(real, knownLibraries);
        Assert.Contains(real, knownRoots);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WatchesAutomaticRootsUntilSteamAppsAppears(bool rootExists)
    {
        var steam = Path.Combine(root, "Steam");
        if (rootExists) Directory.CreateDirectory(steam);
        var locator = new SteamGameLocator([steam], root);
        var token = TestContext.Current.CancellationToken;
        var workshop = SteamGameLocator.WorkshopPath(steam, Ck3.AppId);
        var warning = AppText.T("SteamInstallationNotFoundSetItsFolder");

        var before = await locator.DiscoverAsync(new(), token);
        Assert.Contains(warning, before.Warnings);
        Assert.Empty(before.WorkshopDirectories);
        Assert.Contains(workshop, before.LocalModWatchPaths);
        Assert.Contains(Path.Combine(steam, "steamapps", "libraryfolders.vdf"), before.LocalModWatchPaths);

        Directory.CreateDirectory(workshop);
        var after = await locator.DiscoverAsync(new(), token);
        Assert.DoesNotContain(warning, after.Warnings);
        Assert.Equal(workshop, Assert.Single(after.WorkshopDirectories));
    }

    [Fact]
    public void RegistryRootsAreEmptyOutsideWindows()
    {
        if (OperatingSystem.IsWindows()) return;
        Assert.Empty(SteamRootDiscovery.Read());
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
}
