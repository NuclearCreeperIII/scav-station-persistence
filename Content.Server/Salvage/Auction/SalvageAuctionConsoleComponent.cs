namespace Content.Server.Salvage.Auction;

/// <summary>
/// Currently just a copy of SalvageMagnetComponent, but they do need to be differentiated
/// </summary>
[RegisterComponent]
public sealed partial class SalvageAuctionConsoleComponent : Component
{
    /// <summary>
    /// The max distance at which the magnet will pull in wrecks.
    /// Scales from 50% to 100%.
    /// </summary>
    [DataField]
    public float MagnetSpawnDistance = 64f;

    /// <summary>
    /// How far offset to either side will the magnet wreck spawn.
    /// </summary>
    [DataField]
    public float LateralOffset = 16f;

    /// <summary>
    /// The Salvage Data Component seeds that have been claimed by this console.
    /// </summary>
    [DataField]
    public List<int> ClaimedSeeds = [];
}
