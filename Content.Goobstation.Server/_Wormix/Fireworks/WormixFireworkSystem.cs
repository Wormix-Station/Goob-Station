// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared._Wormix.Fireworks;
using Content.Shared.Interaction.Events;
using Robust.Shared.Player;

namespace Content.Goobstation.Server._Wormix.Fireworks;

/// <summary>
/// Authoritative item-use handling for decorative fireworks.
/// No explosive, damage, or physics projectile systems are involved.
/// </summary>
public sealed class WormixFireworkSystem : EntitySystem
{
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WormixFireworkComponent, UseInHandEvent>(OnUseInHand);
    }

    private void OnUseInHand(EntityUid uid, WormixFireworkComponent component, UseInHandEvent args)
    {
        var xform = Transform(uid);
        if ((xform.GridUid ?? xform.MapUid) is not { } frame)
            return;

        var mapCoords = _transform.GetMapCoordinates(uid, xform);
        var anchorCoords = _transform.ToCoordinates(frame, mapCoords);
        var anchor = SpawnAtPosition("WormixFireworkAnchor", anchorCoords);

        args.Handled = true;
        RaiseNetworkEvent(
            new WormixFireworkLaunchedEvent(GetNetEntity(anchor), component.Style),
            Filter.Pvs(anchor));

        // The visible launch effect continues independently on nearby clients.
        QueueDel(uid);
    }
}
