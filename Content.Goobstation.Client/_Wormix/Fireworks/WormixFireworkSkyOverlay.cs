// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Numerics;
using Content.Goobstation.Shared._Wormix.Fireworks;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.IoC;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.Goobstation.Client._Wormix.Fireworks;

/// <summary>
/// Full-screen sky scene for decorative fireworks. The world remains visible during
/// the fuse; the sky fades in as the rocket launches and fades out after the last sparks.
/// </summary>
public sealed partial class WormixFireworkSkyOverlay : Overlay
{
    private const float FadeInDuration = 0.28f;
    private const float PostShowHoldDuration = 3f;
    private const float FadeOutDuration = 1.15f;

    [Dependency] private IGameTiming _timing = default!;

    private readonly List<FireworkLaunch> _launches = new();

    public override OverlaySpace Space => OverlaySpace.ScreenSpace;

    public WormixFireworkSkyOverlay()
    {
        IoCManager.InjectDependencies(this);
        ZIndex = 90;
    }

    public void Launch(WormixFireworkStyle style, float fuseDuration, int seed)
    {
        _launches.Add(new FireworkLaunch(
            style,
            _timing.RealTime,
            Math.Clamp(fuseDuration, 1f, WormixFireworkComponent.DefaultFuseDuration),
            seed));
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var bounds = args.ViewportBounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        var now = _timing.RealTime;
        _launches.RemoveAll(launch => (now - launch.StartedAt).TotalSeconds >= TotalDuration(launch));
        if (_launches.Count == 0)
            return;

        var left = (float) bounds.Left;
        var top = (float) bounds.Top;
        var width = (float) bounds.Width;
        var height = (float) bounds.Height;
        var screen = args.ScreenHandle;
        var skyOpacity = 0f;

        foreach (var launch in _launches)
        {
            var elapsed = (float) (now - launch.StartedAt).TotalSeconds;
            if (elapsed < launch.FuseDuration)
                continue;

            var afterFuse = elapsed - launch.FuseDuration;
            var showEnd = WormixFireworkComponent.FlightDuration + BurstDuration(launch.Style);
            var fadeIn = Math.Clamp(afterFuse / FadeInDuration, 0f, 1f);
            var fadeOut = afterFuse <= showEnd + PostShowHoldDuration
                ? 1f
                : Math.Clamp((showEnd + PostShowHoldDuration + FadeOutDuration - afterFuse) / FadeOutDuration, 0f, 1f);
            skyOpacity = MathF.Max(skyOpacity, fadeIn * fadeOut);
        }

        if (skyOpacity > 0f)
        {
            screen.DrawRect(
                new UIBox2(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom),
                new Color(0.004f, 0.008f, 0.027f, skyOpacity));

            DrawStars(screen, left, top, width, height, now, skyOpacity);
        }

        foreach (var launch in _launches)
        {
            var elapsed = (float) (now - launch.StartedAt).TotalSeconds;
            DrawLaunch(screen, launch, elapsed, left, top, width, height, skyOpacity);
        }
    }

    private static float TotalDuration(FireworkLaunch launch)
    {
        return launch.FuseDuration
               + WormixFireworkComponent.FlightDuration
               + BurstDuration(launch.Style)
               + PostShowHoldDuration
               + FadeOutDuration;
    }

    private static float BurstDuration(WormixFireworkStyle style)
    {
        return style switch
        {
            WormixFireworkStyle.RedPeony => 2.9f,
            WormixFireworkStyle.BlueChrysanthemum => 3.2f,
            WormixFireworkStyle.GoldenWillow => 4.45f,
            WormixFireworkStyle.RainbowPeony => 3.8f,
            WormixFireworkStyle.CracklingCrown => 3.5f,
            WormixFireworkStyle.Kaleidoscope => 3.7f,
            WormixFireworkStyle.SilverRain => 4.75f,
            WormixFireworkStyle.CometFan => 4.5f,
            WormixFireworkStyle.Ring => 3.65f,
            WormixFireworkStyle.Palm => 4.9f,
            WormixFireworkStyle.KingOfFire => 18.4f,
            WormixFireworkStyle.DevilGoat => 15.7f,
            WormixFireworkStyle.PrismaticCascade => 13.2f,
            WormixFireworkStyle.DragonSpiral => 13.7f,
            WormixFireworkStyle.AuroraFan => 11.8f,
            _ => 3f,
        };
    }

    private static void DrawStars(
        DrawingHandleScreen screen,
        float left,
        float top,
        float width,
        float height,
        TimeSpan now,
        float opacity)
    {
        var time = (float) now.TotalSeconds;
        for (var i = 0; i < 82; i++)
        {
            var x = left + Hash01(i * 3 + 11) * width;
            var y = top + Hash01(i * 7 + 37) * height;
            var phase = time * (0.65f + Hash01(i + 71) * 1.6f) + Hash01(i + 101) * MathF.Tau;
            var twinkle = 0.28f + (MathF.Sin(phase) * 0.5f + 0.5f) * 0.72f;
            var alpha = opacity * twinkle * (0.35f + Hash01(i + 151) * 0.55f);
            var radius = 0.65f + Hash01(i + 181) * 1.05f;

            screen.DrawCircle(
                new Vector2(x, y),
                radius,
                new Color(0.60f, 0.73f, 1f, alpha));
        }
    }

    private static void DrawLaunch(
        DrawingHandleScreen screen,
        FireworkLaunch launch,
        float elapsed,
        float left,
        float top,
        float width,
        float height,
        float skyOpacity)
    {
        var horizontal = 0.39f + Hash01(launch.Seed * 13 + 5) * 0.22f;
        var burstX = left + width * horizontal;
        var burstY = top + height * (0.29f + Hash01(launch.Seed * 17 + 3) * 0.09f);
        var launchPoint = new Vector2(burstX, top + height * 0.91f);
        var burstPoint = new Vector2(burstX, burstY);

        if (elapsed < launch.FuseDuration)
        {
            DrawFuse(screen, launchPoint, elapsed, 1f, launch.Seed);
            return;
        }

        var afterFuse = elapsed - launch.FuseDuration;
        if (launch.Style is WormixFireworkStyle.KingOfFire
            or WormixFireworkStyle.DevilGoat
            or WormixFireworkStyle.PrismaticCascade
            or WormixFireworkStyle.DragonSpiral
            or WormixFireworkStyle.AuroraFan)
        {
            DrawBatteryShow(screen, launch.Style, afterFuse, skyOpacity, launch.Seed, left, top, width, height);
            return;
        }

        if (afterFuse < WormixFireworkComponent.FlightDuration)
        {
            var progress = Math.Clamp(afterFuse / WormixFireworkComponent.FlightDuration, 0f, 1f);
            DrawRocketFlight(screen, launchPoint, burstPoint, progress, skyOpacity, launch.Seed);
            return;
        }

        DrawBurst(
            screen,
            launch.Style,
            burstPoint,
            afterFuse - WormixFireworkComponent.FlightDuration,
            skyOpacity,
            launch.Seed,
            width,
            height);
    }

    private static void DrawFuse(DrawingHandleScreen screen, Vector2 point, float elapsed, float opacity, int seed)
    {
        var flicker = 0.62f + 0.38f * MathF.Sin(elapsed * 31f + seed);
        screen.DrawCircle(point, 11f, new Color(1f, 0.26f, 0.035f, opacity * 0.14f * flicker));
        screen.DrawCircle(point, 5f, new Color(1f, 0.46f, 0.08f, opacity * 0.74f * flicker));
        screen.DrawCircle(point, 2f, new Color(1f, 0.94f, 0.67f, opacity));

        for (var i = 0; i < 5; i++)
        {
            var angle = elapsed * 18f + i * MathF.Tau / 5f;
            var distance = 4f + Hash01(seed + i * 19) * 7f;
            var spark = point + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
            screen.DrawCircle(spark, 1.2f, new Color(1f, 0.62f, 0.17f, opacity * flicker));
        }
    }

    private static void DrawRocketFlight(
        DrawingHandleScreen screen,
        Vector2 start,
        Vector2 destination,
        float progress,
        float opacity,
        int seed)
    {
        var eased = progress * progress;
        var rocket = Vector2.Lerp(start, destination, eased);

        for (var i = 0; i < 14; i++)
        {
            var trailProgress = MathF.Max(0f, progress - i * 0.038f);
            var previousProgress = MathF.Max(0f, trailProgress - 0.038f);
            var from = Vector2.Lerp(start, destination, previousProgress * previousProgress);
            var to = Vector2.Lerp(start, destination, trailProgress * trailProgress);
            var trailAlpha = opacity * (1f - i / 15f);
            screen.DrawLine(from, to, new Color(1f, 0.48f, 0.11f, trailAlpha));
            screen.DrawCircle(to, 1.3f + (8 - i) * 0.15f,
                new Color(1f, 0.67f, 0.23f, trailAlpha * 0.8f));
        }

        screen.DrawCircle(rocket, 13f, new Color(1f, 0.34f, 0.06f, opacity * 0.24f));
        screen.DrawCircle(rocket, 7f, new Color(1f, 0.63f, 0.17f, opacity * 0.88f));
        screen.DrawCircle(rocket, 3f, new Color(1f, 0.98f, 0.80f, opacity));

        for (var i = 0; i < 3; i++)
        {
            var side = (Hash01(seed * 19 + i) - 0.5f) * 16f;
            var fall = Hash01(seed * 23 + i) * 13f;
            var spark = rocket + new Vector2(side, fall);
            screen.DrawCircle(spark, 1.4f, new Color(1f, 0.58f, 0.18f, opacity * 0.75f));
        }
    }

    private static void DrawBurst(
        DrawingHandleScreen screen,
        WormixFireworkStyle style,
        Vector2 center,
        float age,
        float opacity,
        int seed,
        float width,
        float height)
    {
        if (age < 0.22f)
        {
            var flash = 1f - age / 0.22f;
            screen.DrawCircle(center, 20f + age * 160f,
                new Color(1f, 0.82f, 0.48f, opacity * flash * 0.22f));
            screen.DrawCircle(center, 7f + age * 42f,
                new Color(1f, 0.96f, 0.78f, opacity * flash * 0.8f));
        }

        switch (style)
        {
            case WormixFireworkStyle.RedPeony:
                DrawRadial(screen, center, age, opacity, seed, 176, 142f, 46f, 2.9f,
                    new Color(1f, 0.25f, 0.12f), new Color(1f, 0.78f, 0.32f), true);
                break;
            case WormixFireworkStyle.BlueChrysanthemum:
                DrawRadial(screen, center, age, opacity, seed, 204, 160f, 30f, 3.2f,
                    new Color(0.22f, 0.65f, 1f), new Color(0.9f, 0.98f, 1f), true);
                break;
            case WormixFireworkStyle.GoldenWillow:
                DrawWillow(screen, center, age, opacity, seed);
                break;
            case WormixFireworkStyle.RainbowPeony:
                DrawRainbowPeony(screen, center, age, opacity, seed);
                break;
            case WormixFireworkStyle.CracklingCrown:
                DrawCracklingCrown(screen, center, age, opacity, seed, width, height);
                break;
            case WormixFireworkStyle.Kaleidoscope:
                DrawKaleidoscope(screen, center, age, opacity, seed);
                break;
            case WormixFireworkStyle.SilverRain:
                DrawSilverRain(screen, center, age, opacity, seed);
                break;
            case WormixFireworkStyle.CometFan:
                DrawCometFan(screen, center, age, opacity, seed);
                break;
            case WormixFireworkStyle.Ring:
                DrawRing(screen, center, age, opacity, seed);
                break;
            case WormixFireworkStyle.Palm:
                DrawPalm(screen, center, age, opacity, seed);
                break;
        }

        DrawPixelSpray(screen, style, center, age, opacity, seed);
        DrawSmokePuffs(screen, center, age, opacity, seed);
    }

    private static void DrawRadial(
        DrawingHandleScreen screen,
        Vector2 center,
        float age,
        float opacity,
        int seed,
        int count,
        float speed,
        float gravity,
        float lifetime,
        Color primary,
        Color secondary,
        bool glints)
    {
        if (age < 0f || age >= lifetime)
            return;

        var rotation = Hash01(seed * 29 + 7) * MathF.Tau;
        var fade = Math.Clamp(1f - age / lifetime, 0f, 1f);
        for (var i = 0; i < count; i++)
        {
            var random = Hash01(seed * 997 + i * 31);
            var angle = rotation + i * MathF.Tau / count + (random - 0.5f) * 0.12f;
            var particleSpeed = speed * (0.62f + random * 0.72f);
            var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * particleSpeed;
            var current = ParticlePosition(center, velocity, gravity, age);
            var previousAge = MathF.Max(0f, age - 0.11f);
            var previous = ParticlePosition(center, velocity, gravity, previousAge);
            var alpha = opacity * fade;
            var color = i % 4 == 0 ? secondary : primary;

            screen.DrawLine(previous, current, color.WithAlpha(alpha));
            screen.DrawCircle(current, 1.15f + random * 1.35f, color.WithAlpha(alpha));

            if (glints && i % 9 == 0 && age < 0.82f)
            {
                var glint = 2.8f * (1f - age / 0.82f);
                var white = new Color(1f, 0.96f, 0.82f, alpha);
                screen.DrawLine(current - new Vector2(glint, 0f), current + new Vector2(glint, 0f), white);
                screen.DrawLine(current - new Vector2(0f, glint), current + new Vector2(0f, glint), white);
            }
        }
    }

    private static void DrawWillow(DrawingHandleScreen screen, Vector2 center, float age, float opacity, int seed)
    {
        const int count = 188;
        const float lifetime = 4.45f;
        if (age < 0f || age >= lifetime)
            return;

        var rotation = Hash01(seed * 31 + 9) * MathF.Tau;
        var fade = Math.Clamp(1f - age / lifetime, 0f, 1f);
        for (var i = 0; i < count; i++)
        {
            var random = Hash01(seed * 727 + i * 17);
            var angle = rotation + i * MathF.Tau / count;
            var speed = 76f + random * 43f;
            var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed;
            var current = ParticlePosition(center, velocity, 112f, age);
            var previous = ParticlePosition(center, velocity, 112f, MathF.Max(0f, age - 0.18f));
            var alpha = opacity * fade;
            var color = i % 6 == 0
                ? new Color(1f, 0.96f, 0.7f, alpha)
                : new Color(1f, 0.68f + random * 0.18f, 0.18f, alpha);
            screen.DrawLine(previous, current, color);
            screen.DrawCircle(current, 0.9f + random * 0.9f, color);
        }
    }

    private static void DrawRainbowPeony(DrawingHandleScreen screen, Vector2 center, float age, float opacity, int seed)
    {
        for (var wave = 0; wave < 3; wave++)
        {
            var waveAge = age - wave * 0.52f;
            const float lifetime = 2.75f;
            if (waveAge < 0f || waveAge >= lifetime)
                continue;

            var rotation = Hash01(seed * 41 + wave * 13) * MathF.Tau;
            var fade = Math.Clamp(1f - waveAge / lifetime, 0f, 1f);
            const int count = 96;
            for (var i = 0; i < count; i++)
            {
                var random = Hash01(seed * 811 + wave * 97 + i * 19);
                var angle = rotation + i * MathF.Tau / count;
                var speed = (105f + wave * 19f) * (0.78f + random * 0.36f);
                var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed;
                var current = ParticlePosition(center, velocity, 48f, waveAge);
                var previous = ParticlePosition(center, velocity, 48f, MathF.Max(0f, waveAge - 0.1f));
                var color = RainbowColor((i + wave * 3) % 12).WithAlpha(opacity * fade);
                screen.DrawLine(previous, current, color);
                screen.DrawCircle(current, 1.25f + random, color);
            }
        }
    }

    private static void DrawCracklingCrown(
        DrawingHandleScreen screen,
        Vector2 center,
        float age,
        float opacity,
        int seed,
        float width,
        float height)
    {
        for (var burst = 0; burst < 3; burst++)
        {
            var burstAge = age - burst * 0.62f;
            var offset = new Vector2((burst - 1) * width * 0.17f, (burst % 2 == 0 ? -1f : 1f) * height * 0.035f);
            DrawRadial(
                screen,
                center + offset,
                burstAge,
                opacity,
                seed + burst * 23,
                76,
                91f,
                47f,
                1.85f,
                burst == 1 ? new Color(1f, 0.27f, 0.11f) : new Color(1f, 0.62f, 0.16f),
                new Color(1f, 0.98f, 0.82f),
                true);

            if (burstAge is >= 0f and < 1.2f)
            {
                for (var i = 0; i < 10; i++)
                {
                    var angle = Hash01(seed + burst * 101 + i * 7) * MathF.Tau;
                    var distance = 18f + burstAge * 74f + Hash01(i + seed) * 13f;
                    var spark = center + offset + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
                    var alpha = opacity * (1f - burstAge / 1.2f);
                    screen.DrawCircle(spark, 1.3f, new Color(1f, 0.94f, 0.68f, alpha));
                }
            }
        }
    }

    private static void DrawKaleidoscope(DrawingHandleScreen screen, Vector2 center, float age, float opacity, int seed)
    {
        const float lifetime = 3.7f;
        if (age < 0f || age >= lifetime)
            return;

        const int count = 196;
        var fade = Math.Clamp(1f - age / lifetime, 0f, 1f);
        var rotation = Hash01(seed * 47 + 5) * MathF.Tau + age * 0.18f;
        for (var i = 0; i < count; i++)
        {
            var random = Hash01(seed * 919 + i * 23);
            var angle = rotation + i * MathF.Tau / count;
            var petals = 0.48f + 0.52f * MathF.Abs(MathF.Cos(angle * 6f));
            var speed = 118f * petals * (0.7f + random * 0.45f);
            var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed;
            var current = ParticlePosition(center, velocity, 42f, age);
            var previous = ParticlePosition(center, velocity, 42f, MathF.Max(0f, age - 0.1f));
            var color = KaleidoscopeColor(i % 8).WithAlpha(opacity * fade);
            screen.DrawLine(previous, current, color);
            screen.DrawCircle(current, 1.2f + random * 1.2f, color);
        }

        if (age < 1.1f)
        {
            var ring = 18f + age * 105f;
            screen.DrawCircle(center, ring, new Color(0.75f, 0.54f, 1f, opacity * (1f - age / 1.1f) * 0.65f), false);
        }
    }

    private static void DrawSilverRain(DrawingHandleScreen screen, Vector2 center, float age, float opacity, int seed)
    {
        for (var wave = 0; wave < 2; wave++)
        {
            var waveAge = age - wave * 0.68f;
            const float lifetime = 4.05f;
            if (waveAge < 0f || waveAge >= lifetime)
                continue;

            const int count = 112;
            var rotation = Hash01(seed * 53 + wave * 11) * MathF.Tau;
            var fade = Math.Clamp(1f - waveAge / lifetime, 0f, 1f);
            for (var i = 0; i < count; i++)
            {
                var random = Hash01(seed * 1031 + wave * 131 + i * 29);
                var angle = rotation + i * MathF.Tau / count;
                var speed = 82f + random * 37f;
                var velocity = new Vector2(MathF.Cos(angle) * speed, MathF.Sin(angle) * speed - 36f);
                var current = ParticlePosition(center, velocity, 100f, waveAge);
                var previous = ParticlePosition(center, velocity, 100f, MathF.Max(0f, waveAge - 0.18f));
                var color = (i % 5 == 0
                    ? new Color(0.82f, 0.94f, 1f)
                    : new Color(0.92f, 0.97f, 1f)).WithAlpha(opacity * fade);
                screen.DrawLine(previous, current, color);
                screen.DrawCircle(current, 0.9f + random, color);
            }
        }
    }

    private static void DrawCometFan(DrawingHandleScreen screen, Vector2 center, float age, float opacity, int seed)
    {
        const int cometCount = 13;
        const float lifetime = 3.9f;
        for (var i = 0; i < cometCount; i++)
        {
            var cometAge = age - i * 0.075f;
            if (cometAge < 0f || cometAge >= lifetime)
                continue;

            var spread = (i / (float) (cometCount - 1) - 0.5f) * 1.32f;
            var direction = Vector2.Normalize(new Vector2(MathF.Sin(spread), -MathF.Cos(spread)));
            var speed = 135f + Hash01(seed * 67 + i * 17) * 45f;
            var velocity = direction * speed;
            var point = ParticlePosition(center, velocity, 34f, cometAge);
            var fade = Math.Clamp(1f - cometAge / lifetime, 0f, 1f);
            var color = CometColor(i).WithAlpha(opacity * fade);

            for (var tail = 1; tail <= 7; tail++)
            {
                var fromAge = MathF.Max(0f, cometAge - tail * 0.075f);
                var toAge = MathF.Max(0f, cometAge - (tail - 1) * 0.075f);
                var from = ParticlePosition(center, velocity, 34f, fromAge);
                var to = ParticlePosition(center, velocity, 34f, toAge);
                screen.DrawLine(from, to, color.WithAlpha(opacity * fade * (1f - tail / 8f)));
            }

            screen.DrawCircle(point, 2.1f, color);
            screen.DrawCircle(point, 5.2f, color.WithAlpha(opacity * fade * 0.22f));
        }
    }

    private static Vector2 ParticlePosition(Vector2 center, Vector2 velocity, float gravity, float age)
    {
        return center + new Vector2(
            velocity.X * age,
            velocity.Y * age + 0.5f * gravity * age * age);
    }

    private static Color RainbowColor(int index)
    {
        return (index % 12) switch
        {
            0 => new Color(1f, 0.22f, 0.2f),
            1 => new Color(1f, 0.42f, 0.12f),
            2 => new Color(1f, 0.76f, 0.18f),
            3 => new Color(0.92f, 0.95f, 0.24f),
            4 => new Color(0.34f, 0.95f, 0.32f),
            5 => new Color(0.12f, 0.9f, 0.65f),
            6 => new Color(0.12f, 0.85f, 0.95f),
            7 => new Color(0.18f, 0.58f, 1f),
            8 => new Color(0.36f, 0.38f, 1f),
            9 => new Color(0.68f, 0.32f, 1f),
            10 => new Color(0.95f, 0.3f, 0.86f),
            _ => new Color(1f, 0.48f, 0.65f),
        };
    }

    private static Color KaleidoscopeColor(int index)
    {
        return (index % 8) switch
        {
            0 => new Color(0.25f, 0.92f, 1f),
            1 => new Color(0.55f, 0.42f, 1f),
            2 => new Color(1f, 0.35f, 0.78f),
            3 => new Color(1f, 0.72f, 0.28f),
            4 => new Color(0.35f, 1f, 0.72f),
            5 => new Color(0.9f, 0.95f, 1f),
            6 => new Color(0.48f, 0.65f, 1f),
            _ => new Color(1f, 0.42f, 0.42f),
        };
    }

    private static Color CometColor(int index)
    {
        return (index % 6) switch
        {
            0 => new Color(1f, 0.36f, 0.24f),
            1 => new Color(1f, 0.75f, 0.25f),
            2 => new Color(0.32f, 1f, 0.72f),
            3 => new Color(0.25f, 0.75f, 1f),
            4 => new Color(0.72f, 0.46f, 1f),
            _ => new Color(1f, 0.42f, 0.78f),
        };
    }

    private static float Hash01(int value)
    {
        unchecked
        {
            var hash = (uint) value + 0x9E3779B9u;
            hash ^= hash >> 16;
            hash *= 0x7FEB352Du;
            hash ^= hash >> 15;
            hash *= 0x846CA68Bu;
            hash ^= hash >> 16;
            return (hash & 0x00FFFFFFu) / 16777215f;
        }
    }

    private readonly record struct FireworkLaunch(
        WormixFireworkStyle Style,
        TimeSpan StartedAt,
        float FuseDuration,
        int Seed);
}
