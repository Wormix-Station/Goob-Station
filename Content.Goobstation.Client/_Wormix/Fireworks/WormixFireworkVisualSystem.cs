// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared._Wormix.Fireworks;
using Robust.Client.Graphics;

namespace Content.Goobstation.Client._Wormix.Fireworks;

/// <summary>
/// Receives authoritative launches and drives the shared sky scene.
/// </summary>
public sealed partial class WormixFireworkVisualSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlayManager = default!;

    private WormixFireworkSkyOverlay _skyOverlay = default!;

    public override void Initialize()
    {
        base.Initialize();

        _skyOverlay = new WormixFireworkSkyOverlay();
        _overlayManager.AddOverlay(_skyOverlay);

        SubscribeNetworkEvent<WormixFireworkLaunchedEvent>(OnFireworkLaunched);
    }

    public override void Shutdown()
    {
        _overlayManager.RemoveOverlay(_skyOverlay);
        base.Shutdown();
    }

    private void OnFireworkLaunched(WormixFireworkLaunchedEvent ev)
    {
        _skyOverlay.Launch(ev.Style, ev.FuseDuration, ev.Seed);
    }
}
