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

    private static readonly SoundSpecifier FlightSound = new SoundPathSpecifier(
        "/Audio/Effects/thudswoosh.ogg",
        AudioParams.Default.WithVolume(-5f));

    private static readonly SoundSpecifier BurstSound = new SoundCollectionSpecifier(
        "ExplosionSmall",
        AudioParams.Default.WithVolume(-5f));

    private static readonly SoundSpecifier SparkSound = new SoundCollectionSpecifier(
        "sparks",
        AudioParams.Default.WithVolume(-13f).WithVariation(0.12f));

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

        // A few quiet crackles make the long fuse audible without looping a sound file.
        for (var i = 1; i <= 3; i++)
            ScheduleSound(fuseDuration * i / 4f, audioCoordinates, SparkSound);

        ScheduleSound(fuseDuration, audioCoordinates, FlightSound);

        var burstAt = fuseDuration + WormixFireworkComponent.FlightDuration;
        ScheduleSound(burstAt, audioCoordinates, BurstSound);

        // Repeated styles get matching secondary audio cues.
        if (component.Style is WormixFireworkStyle.CracklingCrown or WormixFireworkStyle.Kaleidoscope)
        {
            ScheduleSound(burstAt + 0.65f, audioCoordinates, SparkSound);
            ScheduleSound(burstAt + 1.3f, audioCoordinates, SparkSound);
        }
        else if (component.Style is WormixFireworkStyle.SilverRain or WormixFireworkStyle.GoldenWillow)
        {
            ScheduleSound(burstAt + 1.1f, audioCoordinates, SparkSound);
            ScheduleSound(burstAt + 2.2f, audioCoordinates, SparkSound);
        }
        else if (component.Style == WormixFireworkStyle.RainbowPeony)
        {
            ScheduleSound(burstAt + 0.55f, audioCoordinates, BurstSound);
            ScheduleSound(burstAt + 1.1f, audioCoordinates, BurstSound);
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
