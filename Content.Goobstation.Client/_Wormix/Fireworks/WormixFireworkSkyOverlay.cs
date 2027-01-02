// SPDX-License-Identifier: AGPL-3.0-or-later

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
/// Full-screen firework scene. It is deliberately rendered in ScreenSpace with an
/// opaque sky background, so the station floor, entities, and held items are hidden
/// while the firework is being watched.
/// </summary>
public sealed partial class WormixFireworkSkyOverlay : Overlay
{
    private const float FuseDuration = 0.28f;
    private const float FlightDuration = 1.36f;
    private const float BurstStart = FuseDuration + FlightDuration;
    private const float SceneDuration = 4.9f;
    private const float FadeOutDuration = 0.55f;

    [Dependency] private IGameTiming _timing = default!;

    private readonly List<FireworkLaunch> _launches = new();
    private int _nextSeed;

    public override OverlaySpace Space => OverlaySpace.ScreenSpace;

    public WormixFireworkSkyOverlay()
    {
        IoCManager.InjectDependencies(this);
        ZIndex = 90;
    }

    public void Launch(WormixFireworkStyle style)
    {
        _launches.Add(new FireworkLaunch(style, _timing.RealTime, ++_nextSeed));
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var bounds = args.ViewportBounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        var now = _timing.RealTime;
        _launches.RemoveAll(launch => (now - launch.StartedAt).TotalSeconds >= SceneDuration);
        if (_launches.Count == 0)
            return;

        var latestEnd = _launches[0].StartedAt + TimeSpan.FromSeconds(SceneDuration);
        foreach (var launch in _launches)
        {
            var end = launch.StartedAt + TimeSpan.FromSeconds(SceneDuration);
            if (end > latestEnd)
                latestEnd = end;
        }

        // Keep the sky fully opaque for the whole show; only the final half-second
        // dissolves back to the station viewport.
        var opacity = Math.Clamp(
            (float) (latestEnd - now).TotalSeconds / FadeOutDuration,
            0f,
            1f);

        var left = (float) bounds.Left;
        var top = (float) bounds.Top;
        var width = (float) bounds.Width;
        var height = (float) bounds.Height;
        var screen = args.ScreenHandle;

        screen.DrawRect(
            new UIBox2(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom),
            new Color(0.004f, 0.008f, 0.027f, opacity));

        DrawStars(screen, left, top, width, height, now, opacity);

        foreach (var launch in _launches)
        {
            var elapsed = (float) (now - launch.StartedAt).TotalSeconds;
            DrawLaunch(screen, launch, elapsed, left, top, width, height, opacity);
        }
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
        float opacity)
    {
        var horizontal = 0.39f + Hash01(launch.Seed * 13 + 5) * 0.22f;
        var burstX = left + width * horizontal;
        var burstY = top + height * (0.29f + Hash01(launch.Seed * 17 + 3) * 0.09f);
        var launchPoint = new Vector2(burstX, top + height * 0.91f);
        var burstPoint = new Vector2(burstX, burstY);

        if (elapsed < FuseDuration)
        {
            DrawFuse(screen, launchPoint, elapsed, opacity);
            return;
        }

        if (elapsed < BurstStart)
        {
            var progress = Math.Clamp((elapsed - FuseDuration) / FlightDuration, 0f, 1f);
            DrawRocketFlight(screen, launchPoint, burstPoint, progress, opacity, launch.Seed);
            return;
        }

        DrawBurst(screen, launch.Style, burstPoint, elapsed - BurstStart, opacity, launch.Seed);
    }

    private static void DrawFuse(DrawingHandleScreen screen, Vector2 point, float elapsed, float opacity)
    {
        var flicker = 0.65f + 0.35f * MathF.Sin(elapsed * 58f);
        screen.DrawCircle(point, 11f, new Color(1f, 0.26f, 0.035f, opacity * 0.18f * flicker));
        screen.DrawCircle(point, 5f, new Color(1f, 0.46f, 0.08f, opacity * 0.72f * flicker));
        screen.DrawCircle(point, 2f, new Color(1f, 0.94f, 0.67f, opacity));

        for (var i = 0; i < 5; i++)
        {
            var angle = elapsed * 18f + i * MathF.Tau / 5f;
            var distance = 4f + Hash01(i + 17) * 7f;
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

        for (var i = 0; i < 8; i++)
        {
            var trailProgress = MathF.Max(0f, progress - i * 0.055f);
            var previousProgress = MathF.Max(0f, trailProgress - 0.055f);
            var from = Vector2.Lerp(start, destination, previousProgress * previousProgress);
            var to = Vector2.Lerp(start, destination, trailProgress * trailProgress);
            var trailAlpha = opacity * (1f - i / 9f);
            screen.DrawLine(from, to, new Color(1f, 0.48f, 0.11f, trailAlpha));
            screen.DrawCircle(to, 1.3f + (7 - i) * 0.15f, new Color(1f, 0.67f, 0.23f, trailAlpha * 0.8f));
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
        int seed)
    {
        if (age < 0.22f)
        {
            var flash = 1f - age / 0.22f;
            screen.DrawCircle(center, 20f + age * 160f, new Color(1f, 0.82f, 0.48f, opacity * flash * 0.22f));
            screen.DrawCircle(center, 7f + age * 42f, new Color(1f, 0.96f, 0.78f, opacity * flash * 0.8f));
        }

        if (age < 0.48f)
        {
            var ringProgress = age / 0.48f;
            screen.DrawCircle(center, 8f + ringProgress * 82f,
                new Color(1f, 0.73f, 0.31f, opacity * (1f - ringProgress) * 0.75f), false);
        }

        var count = style == WormixFireworkStyle.BlueChrysanthemum ? 96 : 84;
        var lifetime = style == WormixFireworkStyle.GoldenWillow ? 3.15f : 2.55f;
        if (age >= lifetime)
            return;

        var gravity = style == WormixFireworkStyle.GoldenWillow ? 105f : 48f;
        var baseSpeed = style == WormixFireworkStyle.GoldenWillow ? 92f : 132f;
        var rotation = Hash01(seed * 29 + 7) * MathF.Tau;

        for (var i = 0; i < count; i++)
        {
            var random = Hash01(seed * 997 + i * 31);
            var angle = rotation + i * MathF.Tau / count + (random - 0.5f) * 0.12f;
            var speed = baseSpeed * (0.62f + random * 0.72f);
            var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed;

            var current = ParticlePosition(center, velocity, gravity, age);
            var previousAge = MathF.Max(0f, age - (style == WormixFireworkStyle.GoldenWillow ? 0.16f : 0.10f));
            var previous = ParticlePosition(center, velocity, gravity, previousAge);

            var fade = Math.Clamp(1f - age / lifetime, 0f, 1f);
            var sparkAlpha = opacity * fade;
            var color = SparkColor(style, i).WithAlpha(sparkAlpha);
            screen.DrawLine(previous, current, color);

            var radius = style == WormixFireworkStyle.GoldenWillow
                ? 1.0f + random * 1.0f
                : 1.1f + random * 1.35f;
            screen.DrawCircle(current, radius, color);

            if (i % 8 == 0 && age < 0.72f)
            {
                var glint = 2.5f * (1f - age / 0.72f);
                screen.DrawLine(current - new Vector2(glint, 0f), current + new Vector2(glint, 0f),
                    new Color(1f, 0.94f, 0.76f, sparkAlpha));
                screen.DrawLine(current - new Vector2(0f, glint), current + new Vector2(0f, glint),
                    new Color(1f, 0.94f, 0.76f, sparkAlpha));
            }
        }
    }

    private static Vector2 ParticlePosition(Vector2 center, Vector2 velocity, float gravity, float age)
    {
        return center + new Vector2(
            velocity.X * age,
            velocity.Y * age + 0.5f * gravity * age * age);
    }

    private static Color SparkColor(WormixFireworkStyle style, int index)
    {
        return style switch
        {
            WormixFireworkStyle.RedPeony => index % 4 == 0
                ? new Color(1f, 0.76f, 0.30f)
                : new Color(1f, 0.24f + (index % 3) * 0.07f, 0.12f),
            WormixFireworkStyle.BlueChrysanthemum => index % 3 == 0
                ? new Color(0.88f, 0.98f, 1f)
                : new Color(0.20f, 0.66f + (index % 2) * 0.10f, 1f),
            WormixFireworkStyle.GoldenWillow => index % 5 == 0
                ? new Color(1f, 0.93f, 0.58f)
                : new Color(1f, 0.68f + (index % 3) * 0.06f, 0.20f),
            _ => Color.White,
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
        int Seed);
}
