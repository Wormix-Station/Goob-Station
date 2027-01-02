// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using Content.Goobstation.Shared._Wormix.Fireworks;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Goobstation.Server._Wormix.Fireworks;

/// <summary>
/// Authoritative activation handling and staged, positional firework audio.
/// Fireworks are decorative and never create damaging explosions.
/// </summary>
public sealed partial class WormixFireworkSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private IGameTiming _timing = default!;

    private static readonly SoundSpecifier FuseSound = new SoundPathSpecifier(
        "/Audio/Items/Flare/flare_burn.ogg",
        AudioParams.Default.WithVolume(-7f));

    private static readonly SoundSpecifier FlightSound = new SoundCollectionSpecifier(
        "WormixFireworkLaunch",
        AudioParams.Default.WithVolume(-4f).WithVariation(0.06f));

    private static readonly SoundSpecifier BurstSound = new SoundCollectionSpecifier(
        "WormixFireworkBurst",
        AudioParams.Default.WithVolume(-8f).WithVariation(0.08f));

    private static readonly SoundSpecifier CrackleSound = new SoundCollectionSpecifier(
        "WormixFireworkCrackle",
        AudioParams.Default.WithVolume(-14f).WithVariation(0.08f));

    private static readonly SoundSpecifier GoatBurstSound = new SoundCollectionSpecifier(
        "WormixFireworkBurst",
        AudioParams.Default.WithVolume(-14f).WithVariation(0.08f));

    private static readonly SoundSpecifier KingSequenceSound = new SoundPathSpecifier(
        "/Audio/_Wormix/Fireworks/king_battery_sequence.ogg",
        AudioParams.Default.WithVolume(-17f));

    private static readonly SoundSpecifier GoatVolleySound = new SoundPathSpecifier(
        "/Audio/_Wormix/Fireworks/goat_battery_volley.ogg",
        AudioParams.Default.WithVolume(-16f));

    private readonly List<ScheduledSound> _scheduledSounds = new();
    private int _nextSeed;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WormixFireworkComponent, UseInHandEvent>(OnUseInHand);
        SubscribeLocalEvent<WormixFireworkComponent, ActivateInWorldEvent>(OnActivateInWorld);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        for (var i = 0; i < _scheduledSounds.Count;)
        {
            var scheduled = _scheduledSounds[i];
            if (scheduled.PlayAt > now)
            {
                i++;
                continue;
            }

            _audio.PlayPvs(scheduled.Sound, scheduled.Coordinates);
            _scheduledSounds.RemoveAt(i);
        }
    }

    private void OnUseInHand(EntityUid uid, WormixFireworkComponent component, UseInHandEvent args)
    {
        args.Handled = true;
        StartFirework(uid, component);
    }

    private void OnActivateInWorld(EntityUid uid, WormixFireworkComponent component, ActivateInWorldEvent args)
    {
        args.Handled = true;
        StartFirework(uid, component);
    }

    private void StartFirework(EntityUid uid, WormixFireworkComponent component)
    {
        // Use-in-hand and world activation share one path. The component guard
        // prevents one input from scheduling two shows before QueueDel is flushed.
        if (component.Launched || Deleted(uid))
            return;

        component.Launched = true;

        var fuseDuration = Math.Clamp(component.FuseDuration, 1f, WormixFireworkComponent.DefaultFuseDuration);
        var mapCoordinates = _transform.GetMapCoordinates(uid);
        var audioCoordinates = _transform.ToCoordinates(mapCoordinates);
        var seed = ++_nextSeed;

        _audio.PlayPvs(FuseSound, audioCoordinates);

        var burstAt = fuseDuration + WormixFireworkComponent.FlightDuration;
        if (component.Style == WormixFireworkStyle.KingOfFire)
        {
            // A quiet supplied recording sits underneath the existing thirteen-shot sequence.
            ScheduleSound(fuseDuration, audioCoordinates, KingSequenceSound);

            // Thirteen rockets rise one after another, each with its own report and crackle.
            for (var shot = 0; shot < 13; shot++)
            {
                var launchAt = fuseDuration + shot * 1.12f;
                var shotBurstAt = launchAt + WormixFireworkComponent.FlightDuration;
                ScheduleSound(launchAt, audioCoordinates, FlightSound);
                ScheduleSound(shotBurstAt, audioCoordinates, BurstSound);
                ScheduleSound(shotBurstAt + 0.18f, audioCoordinates, CrackleSound);
                ScheduleSound(shotBurstAt + 0.43f, audioCoordinates, CrackleSound);
                if (shot % 2 == 0)
                    ScheduleSound(shotBurstAt + 0.82f, audioCoordinates, CrackleSound);
            }
        }
        else if (component.Style == WormixFireworkStyle.DevilGoat)
        {
            // Four volleys of six rockets create a dense, multi-colour finale.
            for (var volley = 0; volley < 4; volley++)
            {
                var volleyAt = fuseDuration + volley * 3.35f;
                // The supplied recording layers quietly under this volley without replacing its individual rockets.
                ScheduleSound(volleyAt, audioCoordinates, GoatVolleySound);
                ScheduleSound(volleyAt, audioCoordinates, FlightSound);
                ScheduleSound(volleyAt + 0.2f, audioCoordinates, FlightSound);
                for (var shot = 0; shot < 6; shot++)
                {
                    var shotBurstAt = volleyAt + WormixFireworkComponent.FlightDuration + shot * 0.085f;
                    ScheduleSound(shotBurstAt, audioCoordinates, GoatBurstSound);
                    ScheduleSound(shotBurstAt + 0.16f, audioCoordinates, CrackleSound);
                    ScheduleSound(shotBurstAt + 0.38f, audioCoordinates, CrackleSound);
                }
            }
        }
        else if (component.Style is WormixFireworkStyle.PrismaticCascade
            or WormixFireworkStyle.DragonSpiral
            or WormixFireworkStyle.AuroraFan)
        {
            // Angled batteries launch each shell separately; every report follows its own flight.
            var shotCount = component.Style switch
            {
                WormixFireworkStyle.PrismaticCascade => 10,
                WormixFireworkStyle.DragonSpiral => 12,
                _ => 9,
            };
            var shotInterval = component.Style switch
            {
                WormixFireworkStyle.PrismaticCascade => 0.62f,
                WormixFireworkStyle.DragonSpiral => 0.54f,
                _ => 0.48f,
            };

            for (var shot = 0; shot < shotCount; shot++)
            {
                var launchAt = fuseDuration + shot * shotInterval;
                var shotBurstAt = launchAt + WormixFireworkComponent.FlightDuration;
                ScheduleSound(launchAt, audioCoordinates, FlightSound);
                ScheduleSound(shotBurstAt, audioCoordinates, BurstSound);
                ScheduleSound(shotBurstAt + 0.18f, audioCoordinates, CrackleSound);
                ScheduleSound(shotBurstAt + 0.46f, audioCoordinates, CrackleSound);
                if (shot % 2 == 0)
                    ScheduleSound(shotBurstAt + 0.82f, audioCoordinates, CrackleSound);
            }
        }
        else
        {
            ScheduleSound(fuseDuration, audioCoordinates, FlightSound);
            ScheduleSound(burstAt, audioCoordinates, BurstSound);
            // A short sequence of bright crackles follows the visible fragment breakup.
            for (var crackle = 0; crackle < 5; crackle++)
                ScheduleSound(burstAt + 0.14f + crackle * 0.21f, audioCoordinates, CrackleSound);
            if (component.Style == WormixFireworkStyle.RainbowPeony)
            {
                ScheduleSound(burstAt + 0.55f, audioCoordinates, BurstSound);
                ScheduleSound(burstAt + 1.1f, audioCoordinates, BurstSound);
            }
        }

        RaiseNetworkEvent(
            new WormixFireworkLaunchedEvent(mapCoordinates, component.Style, fuseDuration, seed),
            Filter.Pvs(mapCoordinates));

        // Audio and visuals are detached from the item before it is consumed.
        QueueDel(uid);
    }

    private void ScheduleSound(float delay, EntityCoordinates coordinates, SoundSpecifier sound)
    {
        _scheduledSounds.Add(new ScheduledSound(
            _timing.CurTime + TimeSpan.FromSeconds(delay),
            coordinates,
            sound));
    }

    private readonly record struct ScheduledSound(
        TimeSpan PlayAt,
        EntityCoordinates Coordinates,
        SoundSpecifier Sound);
}
