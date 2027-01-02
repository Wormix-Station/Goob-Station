// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using Content.Goobstation.Shared._Wormix.Fireworks;
using Content.Shared.Interaction.Events;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Goobstation.Server._Wormix.Fireworks;

/// <summary>
/// Authoritative item-use handling and staged, positional firework audio.
/// The firework remains purely decorative and never creates a damaging explosion.
/// </summary>
public sealed partial class WormixFireworkSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedMapSystem _map = default!;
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

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WormixFireworkComponent, UseInHandEvent>(OnUseInHand);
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
        var mapCoordinates = _transform.GetMapCoordinates(uid);
        var mapEntity = _map.GetMapEntityId(mapCoordinates.MapId);
        var audioCoordinates = new EntityCoordinates(mapEntity, mapCoordinates.Position);

        args.Handled = true;

        // Play the fuse immediately. The remaining cues are scheduled from the same
        // authoritative start time as the visual launch event.
        _audio.PlayPvs(FuseSound, audioCoordinates);
        ScheduleSound(0.28f, audioCoordinates, FlightSound);
        ScheduleSound(1.64f, audioCoordinates, BurstSound);
        ScheduleSound(1.98f, audioCoordinates, SparkSound);
        ScheduleSound(2.42f, audioCoordinates, SparkSound);
        ScheduleSound(2.86f, audioCoordinates, SparkSound);

        RaiseNetworkEvent(
            new WormixFireworkLaunchedEvent(mapCoordinates, component.Style),
            Filter.Pvs(mapCoordinates));

        // Audio is attached to map coordinates, not to the consumed item.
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
