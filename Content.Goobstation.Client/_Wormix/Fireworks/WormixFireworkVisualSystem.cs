// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Client.Particles;
using Content.Goobstation.Shared._Wormix.Fireworks;
using Content.Goobstation.Shared.Particles;
using Robust.Shared.Prototypes;

namespace Content.Goobstation.Client._Wormix.Fireworks;

/// <summary>
/// Replays firework visuals locally. Only one rocket emitter and one burst emitter
/// are used per launch; individual sparks are simulated by the particle renderer.
/// </summary>
public sealed class WormixFireworkVisualSystem : EntitySystem
{
    [Dependency] private readonly ParticleSystem _particles = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    private static readonly ProtoId<ParticleEffectPrototype> RedPeony = "WormixFireworkRocketPeony";
    private static readonly ProtoId<ParticleEffectPrototype> BlueChrysanthemum = "WormixFireworkRocketChrysanthemum";
    private static readonly ProtoId<ParticleEffectPrototype> GoldenWillow = "WormixFireworkRocketWillow";

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<WormixFireworkLaunchedEvent>(OnFireworkLaunched);
    }

    private void OnFireworkLaunched(WormixFireworkLaunchedEvent ev)
    {
        var anchor = GetEntity(ev.Anchor);
        if (!Exists(anchor))
            return;

        var effect = ev.Style switch
        {
            WormixFireworkStyle.RedPeony => RedPeony,
            WormixFireworkStyle.BlueChrysanthemum => BlueChrysanthemum,
            WormixFireworkStyle.GoldenWillow => GoldenWillow,
            _ => RedPeony,
        };

        _particles.CreateParticle(effect, _transform.GetMapCoordinates(anchor));
    }
}
