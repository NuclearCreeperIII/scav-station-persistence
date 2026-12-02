using Robust.Shared.Serialization;

namespace Content.Shared.Salvage.Auction;

[Serializable, NetSerializable]
public sealed class SalvageAuctionConsoleBoundUserInterfaceState : BoundUserInterfaceState
{
    public TimeSpan NextOffer;
    public bool Claimed;

    public TimeSpan Cooldown;

    public int ActiveSeed;

    public List<int> Offers;

    public SalvageAuctionConsoleBoundUserInterfaceState(List<int> offers)
    {
        Offers = offers;
    }
}
