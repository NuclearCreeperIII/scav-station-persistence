using Robust.Shared.Serialization;

namespace Content.Shared.Salvage.Auction;

/// <summary>
/// Claim an offer from the magnet UI.
/// </summary>
[Serializable, NetSerializable]
public sealed class AuctionConsolePurchaseEvent : BoundUserInterfaceMessage
{
    public int Index;
}
