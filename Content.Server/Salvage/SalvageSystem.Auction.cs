using Content.Server.Salvage.Magnet;
using Content.Shared.Mobs.Components;
using Content.Shared.Procedural;
using Content.Shared.Radio;
using Content.Shared.Salvage.Magnet;
using Robust.Shared.Exceptions;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Content.Server._NF.Bank;
using Content.Server.Popups;
using Content.Server.Salvage.Auction;
using Content.Shared.Procedural.DungeonGenerators;
using Content.Shared.Salvage.Auction;
using Robust.Shared.Audio;

namespace Content.Server.Salvage;

public sealed partial class SalvageSystem
{
    [Dependency] private BankSystem _bank = default!;
    [Dependency] private PopupSystem _popup = default!;
    private static readonly SoundPathSpecifier ApproveSound = new("/Audio/Effects/Cargo/ping.ogg");
    private static readonly SoundCollectionSpecifier DenySound = new ("CargoError");


    private void InitializeAuction()
    {
        SubscribeLocalEvent<SalvageAuctionConsoleComponent, AuctionConsolePurchaseEvent>(OnAuctionPurchase);
        SubscribeLocalEvent<SalvageAuctionConsoleComponent, ComponentStartup>(OnAuctionConsoleStartup);
        SubscribeLocalEvent<SalvageAuctionConsoleComponent, AnchorStateChangedEvent>(OnAuctionConsoleAnchored);
    }

    private void OnAuctionPurchase(EntityUid uid, SalvageAuctionConsoleComponent component, ref AuctionConsolePurchaseEvent args)
    {

        if (!TryComp(uid, out SalvageMagnetDataComponent? dataComp))
        {
            return;
        }

        var index = args.Index;
        var buyer = args.Actor;
        async void TryPurchase()
        {
            try
            {
                await TryAuctionPurchase((uid, dataComp), index, (uid, component), buyer);
                UpdateAuctionConsoleUI((uid, component), Transform(uid));
            }
            catch (Exception e)
            {
                _runtimeLog.LogException(e, $"{nameof(SalvageSystem)}.{nameof(TryAuctionPurchase)}");
            }
        }
        TryPurchase();
    }

    private void OnAuctionConsoleStartup(EntityUid uid, SalvageAuctionConsoleComponent component, ComponentStartup args)
    {
        UpdateAuctionConsoleUI((uid, component), Transform(uid));
    }

    private void OnAuctionConsoleAnchored(EntityUid uid, SalvageAuctionConsoleComponent component, ref AnchorStateChangedEvent args)
    {
        if (!args.Anchored)
            return;

        UpdateAuctionConsoleUI((uid, component), args.Transform);
    }

    private void UpdateAuctionConsoleUI(Entity<SalvageAuctionConsoleComponent> entity, TransformComponent xform)
    {

        if (!TryComp(entity, out SalvageMagnetDataComponent? dataComp))
            return;

        _ui.SetUiState(entity.Owner, SalvageAuctionConsoleUiKey.Key,
            new SalvageAuctionConsoleBoundUserInterfaceState(dataComp.Offered, dataComp.ClaimedSeeds)
            {
                Cooldown = dataComp.OfferCooldown,
                NextOffer = dataComp.NextOffer,
                DebrisPrice = entity.Comp.DebrisPrice,
                SalvageMapPriceModifiers = entity.Comp.SalvageMapPriceModifiers,
            });
    }

    private void UpdateAuctionConsoleUIs(Entity<SalvageMagnetDataComponent> data)
    {
        if (!TryComp(data, out SalvageAuctionConsoleComponent? dataComp))
            return;
        UpdateAuctionConsoleUI((data.Owner, dataComp), Transform(data.Owner));
    }

    private async Task TryAuctionPurchase(Entity<SalvageMagnetDataComponent> data, int index, Entity<SalvageAuctionConsoleComponent> console, EntityUid buyer)
    {
        //TODO: may want to display balance onscreen
        // add accept and fail noises
        var seed = data.Comp.Offered[index];

        if (data.Comp.ClaimedSeeds.Contains(seed))
            return;

        var offering = GetSalvageOffering(seed);

        //Try to charge the bank account, if possible
        var offeringPrice = offering switch
        {
            DebrisOffering debris => ApplyRatingModifier(console.Comp.DebrisPrice, debris.Rating),
            SalvageOffering wreck => ApplyScaledRating(wreck.SalvageMap.Price, wreck.SalvageMap.Rating, console.Comp),
            _ => throw new ArgumentOutOfRangeException()
        };

        _bank.TryGetBalance(buyer, out var balance);

        // Not enough balance
        if (offeringPrice > balance)
        {
            _popup.PopupCursor(Loc.GetString("cargo-console-insufficient-funds", ("cost", offeringPrice)), buyer);
            _audio.PlayPvs(_audio.ResolveSound(DenySound), console);
            return;
        }

        var salvMap = _mapSystem.CreateMap();
        var salvMapXform = Transform(salvMap);

        // Set values while awaiting asteroid dungeon if relevant so we can't double-take offers.
        data.Comp.ClaimedSeeds.Add(seed);
        UpdateAuctionConsoleUIs(data);

        var salvageName = "salvage-auction-default";

        switch (offering)
        {
            case DebrisOffering debris:
                var debrisProto = ProtoMan.Index<DungeonConfigPrototype>(debris.Id);
                var debrisConfig = new DungeonConfig
                {
                    Layers =
                    [
                        ..debrisProto.Layers.OfType<NoiseDunGen>()
                            .Select(d => new NoiseDunGen
                            {
                                Iterations = d.Iterations,
                                TileCap = ApplyRatingModifier(d.TileCap, debris.Rating),
                                CapStd = ApplyRatingModifier(d.CapStd, debris.Rating),
                                Layers = d.Layers,
                            }),
                        ..debrisProto.Layers.Where(l => l is not NoiseDunGen),
                    ],
                    MaxCount = debrisProto.MaxCount,
                    MinCount = debrisProto.MinCount,
                    MaxOffset = debrisProto.MaxOffset,
                    MinOffset = debrisProto.MinOffset,
                    ReserveTiles = debrisProto.ReserveTiles,
                };

                var debrisGrid = _mapSystem.CreateGridEntity(salvMap);
                await _dungeon.GenerateDungeonAsync(debrisConfig, debrisGrid.Owner, debrisGrid.Comp, Vector2i.Zero, seed);
                break;
            case SalvageOffering wreck:
                var salvageProto = wreck.SalvageMap;

                if (!_loader.TryLoadGrid(salvMapXform.MapID, salvageProto.MapPath, out _))
                {
                    Report(console, MagnetChannel, "salvage-system-announcement-spawn-debris-disintegrated");
                    _mapSystem.DeleteMap(salvMapXform.MapID);
                    return;
                }

                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        Box2? bounds = null;

        if (salvMapXform.ChildCount == 0)
        {
            Report(console.Owner, MagnetChannel, "salvage-system-announcement-spawn-no-debris-available");
            _audio.PlayPvs(_audio.ResolveSound(DenySound), console);
            return;
        }

        var mapChildren = salvMapXform.ChildEnumerator;

        while (mapChildren.MoveNext(out var mapChild))
        {
            // If something went awry in dungen.
            if (!_gridQuery.TryGetComponent(mapChild, out var childGrid))
                continue;

            var childAABB = _transform.GetWorldMatrix(mapChild).TransformBox(childGrid.LocalAABB);
            bounds = bounds?.Union(childAABB) ?? childAABB;
        }

        var consoleXform = Transform(console.Owner);
        var consoleGridUid = consoleXform.GridUid;
        var attachedBounds = new Box2Rotated();
        var mapId = MapId.Nullspace;
        Angle worldAngle;

        if (consoleGridUid != null)
        {
            var magnetGridXform = Transform(consoleGridUid.Value);
            var (gridPos, gridRot) = _transform.GetWorldPositionRotation(magnetGridXform);
            var gridAABB = _gridQuery.GetComponent(consoleGridUid.Value).LocalAABB;

            attachedBounds = new Box2Rotated(gridAABB.Translated(gridPos), gridRot, gridPos);

            worldAngle = (gridRot + consoleXform.LocalRotation.Opposite()) - MathF.PI / 2;
            mapId = magnetGridXform.MapID;
        }
        else
        {
            worldAngle = _random.NextAngle();
        }

        if (!TryGetSalvagePlacementLocation(console, mapId, attachedBounds, bounds!.Value, worldAngle, out var spawnLocation, out var spawnAngle))
        {
            Report(console.Owner, MagnetChannel, "salvage-system-announcement-spawn-no-debris-available");
            _mapSystem.DeleteMap(salvMapXform.MapID);
            _audio.PlayPvs(_audio.ResolveSound(DenySound), console);
            return;
        }

        // I have no idea if we want to return on failure or not
        // but I assume trying to set the parent with a null value wouldn't have worked out anyways
        if (!_mapSystem.TryGetMap(spawnLocation.MapId, out var spawnUid))
            return;

        data.Comp.ActiveEntities = null;
        mapChildren = salvMapXform.ChildEnumerator;

        // It worked, move it into position and cleanup values.
        while (mapChildren.MoveNext(out var mapChild))
        {
            var salvXForm = Transform(mapChild);
            var localPos = salvXForm.LocalPosition;

            _transform.SetParent(mapChild, salvXForm, spawnUid.Value);
            _transform.SetWorldPositionRotation(mapChild, spawnLocation.Position + localPos, spawnAngle, salvXForm);
        }

        if (!_bank.TryBankWithdraw(buyer, offeringPrice))
        {
            _popup.PopupCursor("Withdraw error!", buyer); //Unlike the cargo console we cant easily abort at this point
            _audio.PlayPvs(_audio.ResolveSound(DenySound), console);
        }

        Report(console.Owner, MagnetChannel, "salvage-auction-announcement-purchased", ("name", salvageName));
        _audio.PlayPvs(ApproveSound, console);
        _mapSystem.DeleteMap(salvMapXform.MapID);

        data.Comp.Announced = false;
    }

    private static int ApplyRatingModifier(double value, double rating)
    {
        return (int)(value * rating * 0.01);
    }

    private static int ApplyScaledRating(double value, double rating, SalvageAuctionConsoleComponent consoleComp)
    {
        var salvModifiers = consoleComp.SalvageMapPriceModifiers;

        var min = salvModifiers.Keys.First(x => x <= rating);
        var max = salvModifiers.Keys.Last(x => x >= rating);

        if (min == max)
            return (int)(value * salvModifiers[min]);

        var percentage = (rating - min) / (max - min);
        var modifier = salvModifiers[min] + percentage *
            (salvModifiers[max] - salvModifiers[min]);

        return (int)(value * modifier);
    }

    private bool TryGetSalvagePlacementLocation(Entity<SalvageAuctionConsoleComponent> console, MapId mapId, Box2Rotated attachedBounds, Box2 bounds, Angle worldAngle, out MapCoordinates coords, out Angle angle)
    {
        var attachedAABB = attachedBounds.CalcBoundingBox();
        var magnetPos = _transform.GetWorldPosition(console) + worldAngle.ToVec() * bounds.MaxDimension;
        var origin = attachedAABB.ClosestPoint(magnetPos);
        var fraction = 0.50f;
        var grids = new List<Entity<MapGridComponent>>();

        // Thanks 20kdc
        for (var i = 0; i < 20; i++)
        {
            var randomPos = origin +
                            worldAngle.ToVec() * (console.Comp.MagnetSpawnDistance * fraction) +
                            (worldAngle + Math.PI / 2).ToVec() * _random.NextFloat(-console.Comp.LateralOffset, console.Comp.LateralOffset);
            var finalCoords = new MapCoordinates(randomPos, mapId);

            angle = _random.NextAngle();
            var box2 = Box2.CenteredAround(finalCoords.Position, bounds.Size);
            var box2Rot = new Box2Rotated(box2, angle, finalCoords.Position);

            // This doesn't stop it from spawning on top of random things in space
            // Might be better like this, ghosts could stop it before
            grids.Clear();
            _mapSystem.FindGridsIntersecting(finalCoords.MapId, box2Rot, ref grids);
            if (grids.Count > 0)
            {
                // Bump it further and further just in case.
                fraction += 0.1f;
                continue;
            }

            coords = finalCoords;
            return true;
        }

        angle = Angle.Zero;
        coords = MapCoordinates.Nullspace;
        return false;
    }
}
