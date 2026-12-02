using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>
    ///     Duration for missions
    /// </summary>
    public static readonly CVarDef<float>
        SalvageExpeditionDuration = CVarDef.Create("salvage.expedition_duration", 660f, CVar.REPLICATED);

    /// <summary>
    ///     Cooldown for missions.
    /// </summary>
    public static readonly CVarDef<float>
        SalvageExpeditionCooldown = CVarDef.Create("salvage.expedition_cooldown", 780f, CVar.REPLICATED);

    /// <summary>
    ///     Cooldown for auctions.
    /// </summary>
    public static readonly CVarDef<float>
        SalvageAuctionCooldown = CVarDef.Create("salvage.auction_cooldown", 200f, CVar.REPLICATED);

    /// <summary>
    ///     Multiplied against an auction entry's rating to calculate the price.
    /// </summary>
    public static readonly CVarDef<float>
        SalvageAuctionPriceMultiplier = CVarDef.Create("salvage.auction_price_modifier", 3000f, CVar.REPLICATED);
}
