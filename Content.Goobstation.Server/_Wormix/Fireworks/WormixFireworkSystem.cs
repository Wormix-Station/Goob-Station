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
        var coordinates = _transform.GetMapCoordinates(uid);

        args.Handled = true;
        RaiseNetworkEvent(
            new WormixFireworkLaunchedEvent(coordinates, component.Style),
            Filter.Pvs(coordinates));

        // The visual effect continues independently on nearby clients.
        QueueDel(uid);
    }
}
