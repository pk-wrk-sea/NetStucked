using NetStucked.Core;
using Xunit;

namespace NetStucked.Tests;

public sealed class WifiProfileCardTests
{
    private static readonly WifiProfile Profile = new("IT profile", "corp", "636F7270", "WPA2-Enterprise", "PEAP / MSCHAPv2", false, false, 1, "");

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
