using NetStucked.Core;
using NetStucked.Infrastructure;
using Xunit;

namespace NetStucked.Tests;

public sealed class WifiProfileCardTests
{
    private static readonly WifiProfile Profile = new("IT profile", "corp", "636F7270", "WPA2-Enterprise", "PEAP / MSCHAPv2", false, false, 1, "")
        { SupportsUserPassword = true, Cipher = "AES" };

    [Fact]
    public void CipherMismatchNeverMapsAnUnnamedNetworkToTheAccount()
    {
        var cards = WifiCard.Create(Snapshot([new("corp", Profile.SsidHex, "", Profile.Security, 99, true, "TKIP"),
            new("corp", Profile.SsidHex, "", Profile.Security, 61, true, "AES")]), new HashSet<string> { Profile.Name });
        var saved = Assert.Single(cards, card => card.Profile is not null);
        Assert.Equal(61, saved.Signal);
        var other = Assert.Single(cards, card => card.Profile is null);
        Assert.False(other.CanSaveAccount);
        Assert.False(other.HasSavedAccount);
    }

    [Fact]
    public async Task VisibleProfilesRoundTripPerAdapterAndPreserveOldSettings()
    {
        var temp = Directory.CreateTempSubdirectory();
        try
        {
            string path = Path.Combine(temp.FullName, "settings.json");
            await File.WriteAllTextAsync(path, """{"SchemaVersion":1,"Theme":"Dark"}""");
            var store = new UserSettingsStore(temp.FullName);
            Assert.Empty(store.Preferences.VisibleWifiProfiles);
            var first = Guid.NewGuid();
            var second = Guid.NewGuid();
            store.Preferences.VisibleWifiProfiles[first] = ["Office", "office", "ห้องประชุม"];
            store.Preferences.VisibleWifiProfiles[second] = ["Home"];
            await store.SaveAsync();
            var read = new UserSettingsStore(temp.FullName);
            Assert.Null(read.LoadError);
            Assert.Equal("Dark", read.Preferences.Theme);
            Assert.True(read.Preferences.VisibleWifiProfiles[first].SetEquals(["Office", "office", "ห้องประชุม"]));
            Assert.Equal("Home", Assert.Single(read.Preferences.VisibleWifiProfiles[second]));
        }
        finally { File.Delete(Path.Combine(temp.FullName, "settings.json")); temp.Delete(); }
    }

    [Fact]
    public void SameSsidCardsShowTheDistinctWindowsProfileNames()
    {
        var snapshot = Snapshot([]) with { Profiles = [Profile, Profile with { Name = "Guest" }] };
        var cards = WifiCard.Create(snapshot, new HashSet<string>());
        Assert.All(cards, card => Assert.True(card.HasDistinctProfileName));
        Assert.NotEqual(cards[0].ProfileLabel, cards[1].ProfileLabel);
    }

    [Fact]
    public void SameSsidWithDifferentSecurityDoesNotGetTheSavedEnterpriseAccount()
    {
        var cards = WifiCard.Create(Snapshot([new("corp", Profile.SsidHex, "", "Open", 90, true)]), new HashSet<string> { Profile.Name });
        var enterprise = Assert.Single(cards, card => card.Profile is not null);
        Assert.False(enterprise.Connectable);
        Assert.True(enterprise.HasSavedAccount);
        var open = Assert.Single(cards, card => card.Profile is null);
        Assert.False(open.HasSavedAccount);
        Assert.False(open.Connectable);
    }

    [Fact]
    public void LocationRestrictionRetainsTheWindowsProfileWithoutPretendingItIsOutOfRange()
    {
        var snapshot = Snapshot([]) with { AvailabilityKnown = false };
        var card = Assert.Single(WifiCard.Create(snapshot, new HashSet<string>()));
        Assert.Equal("Availability unknown", card.Availability);
        Assert.True(card.Connectable);
        Assert.Null(card.Signal);
    }

    [Fact]
    public void KnownProfileCollapsesDuplicateNetworkObservationsAndRespectsManagedAccounts()
    {
        var snapshot = Snapshot([new("corp", Profile.SsidHex, Profile.Name, Profile.Security, 50, false),
            new("corp", Profile.SsidHex, Profile.Name, Profile.Security, 70, true)]) with { Profiles = [Profile with { PolicyManaged = true }] };
        var card = Assert.Single(WifiCard.Create(snapshot, new HashSet<string>()));
        Assert.Equal(70, card.Signal);
        Assert.False(card.CanSaveAccount);
        Assert.True(card.Connectable);
    }

    private static WifiSnapshot Snapshot(WifiNetwork[] networks) => new(DateTimeOffset.UtcNow,
        new(Guid.NewGuid(), "Test adapter", "Disconnected"), [Profile], networks, null, null, null, AdapterIpConfiguration.Empty);
}
