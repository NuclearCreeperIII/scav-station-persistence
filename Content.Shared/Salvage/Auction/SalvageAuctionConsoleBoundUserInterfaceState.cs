using Robust.Shared.Serialization;

namespace Content.Shared.Salvage.Auction;

[Serializable, NetSerializable]
public sealed class SalvageAuctionConsoleBoundUserInterfaceState : BoundUserInterfaceState
{
    public TimeSpan NextOffer;

    public TimeSpan Cooldown;

    public List<int> Offers;
    public List<int> Claimed;

    public SalvageAuctionConsoleBoundUserInterfaceState(List<int> offers, List<int> claimed)
    {
        Offers = offers;
        Claimed = claimed;
    }
}
