using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Content.Shared.Procedural;
using Content.Shared.Salvage.Expeditions;
using Content.Shared.Salvage.Expeditions.Modifiers;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using System.Linq;
using Content.Client.Message;
using Content.Shared.Salvage.Auction;
using Content.Shared.Salvage.Magnet;

namespace Content.Client.Salvage.UI;

[UsedImplicitly]
public sealed partial class SalvageAuctionConsoleBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private OfferingWindow? _window;

    [Dependency] private IConfigurationManager _cfgManager = default!;
    [Dependency] private IEntityManager _entManager = default!;
    [Dependency] private ILogManager _logManager = default!;

    public SalvageAuctionConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        IoCManager.InjectDependencies(this);
    }

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindowCenteredLeft<OfferingWindow>();
        _window.Title = Loc.GetString("salvage-auction-window-title");
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is not SalvageAuctionConsoleBoundUserInterfaceState current || _window == null)
            return;

        _window.ClearOptions();
        _window.Cooldown = current.Cooldown;
        _window.NextOffer = current.NextOffer;

        var salvageSystem = _entManager.System<SalvageSystem>();

        for (var i = 0; i < current.Offers.Count; i++)
        {
            var seed = current.Offers[i];
            var offer = salvageSystem.GetSalvageOffering(seed);
            var option = new OfferingWindowOption();
            option.MinWidth = 210f;
            option.Claimed = option.Disabled = current.Claimed.Contains(seed);
            var claimIndex = i;

            option.ClaimPressed += _ =>
            {
                SendMessage(new AuctionConsolePurchaseEvent
                {
                    Index = claimIndex
                });
                option.Claimed = option.Disabled = true;
            };

            double rating;
            int price;

            switch (offer)
            {
                case DebrisOffering debris:
                    option.Title = Loc.GetString($"salvage-magnet-debris-{debris.Id}");
                    rating = debris.Rating;
                    price = (int)(debris.Rating * 0.01 * 3000);
                    break;
                case SalvageOffering salvage:
                    option.Title = Loc.GetString($"salvage-map-wreck");
                    rating = salvage.SalvageMap.Rating;
                    price = salvage.SalvageMap.Price;

                    var nameContainer = new BoxContainer
                    {
                        Orientation = BoxContainer.LayoutOrientation.Horizontal,
                        HorizontalExpand = true,
                    };
                    var nameLabel = new Label
                    {
                        Text = Loc.GetString("salvage-map-wreck-desc-name"),
                        HorizontalAlignment = Control.HAlignment.Left,
                    };

                    var nameValueLabel = new RichTextLabel
                    {
                        HorizontalAlignment = Control.HAlignment.Right,
                        HorizontalExpand = true,
                    };
                    nameValueLabel.SetMarkup(salvage.SalvageMap.Name);

                    nameContainer.AddChild(nameLabel);
                    nameContainer.AddChild(nameValueLabel);
                    option.AddContent(nameContainer);

                    break;
                default:
                    continue;
            }

            var ratingContainer = new BoxContainer
            {
                Orientation = BoxContainer.LayoutOrientation.Horizontal,
                HorizontalExpand = true,
            };
            var ratingLabel = new Label
            {
                Text = Loc.GetString("salvage-map-wreck-desc-rating"), HorizontalAlignment = Control.HAlignment.Left,
            };

            var ratingValueLabel = new RichTextLabel
            {
                HorizontalAlignment = Control.HAlignment.Right, HorizontalExpand = true,
            };
            ratingValueLabel.SetMarkup(rating.ToString());

            ratingContainer.AddChild(ratingLabel);
            ratingContainer.AddChild(ratingValueLabel);
            option.AddContent(ratingContainer);

            var priceContainer = new BoxContainer
            {
                Orientation = BoxContainer.LayoutOrientation.Horizontal,
                HorizontalExpand = true,
            };
            var priceLabel = new Label
            {
                Text = Loc.GetString("salvage-map-wreck-desc-price"), HorizontalAlignment = Control.HAlignment.Left,
            };

            var priceValueLabel = new RichTextLabel
            {
                HorizontalAlignment = Control.HAlignment.Right, HorizontalExpand = true,
            };
            priceValueLabel.SetMarkup(price.ToString());

            priceContainer.AddChild(priceLabel);
            priceContainer.AddChild(priceValueLabel);

            option.AddContent(priceContainer);

            _window.AddOption(option);
        }
    }
}
