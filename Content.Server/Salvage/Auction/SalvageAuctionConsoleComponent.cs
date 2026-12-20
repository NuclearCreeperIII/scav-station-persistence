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
    /// The price of a full-size procedural debris.
    /// </summary>
    [DataField]
    public int DebrisPrice = 9500;

    /// <summary>
    /// The modifiers applied to salvage maps' sale prices, scaled to their rating.
    /// </summary>
    [DataField]
    public Dictionary<int, float> SalvageMapPriceModifiers = new ()
    {
        { 0, 0.1f },
        { 10, 0.1f },
        { 40, 0.5f },
        { 80, 1f },
        { 100, 2f },
    };

}
