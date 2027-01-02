// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Numerics;
using Content.Goobstation.Shared._Wormix.Fireworks;
using Robust.Client.Graphics;
using Robust.Shared.Maths;

namespace Content.Goobstation.Client._Wormix.Fireworks;

public sealed partial class WormixFireworkSkyOverlay
{
    private static readonly WormixFireworkStyle[] KingBatterySequence =
    {
        WormixFireworkStyle.RedPeony,
        WormixFireworkStyle.BlueChrysanthemum,
        WormixFireworkStyle.GoldenWillow,
        WormixFireworkStyle.Ring,
        WormixFireworkStyle.RainbowPeony,
        WormixFireworkStyle.CracklingCrown,
        WormixFireworkStyle.Palm,
        WormixFireworkStyle.Kaleidoscope,
        WormixFireworkStyle.SilverRain,
        WormixFireworkStyle.CometFan,
        WormixFireworkStyle.BlueChrysanthemum,
        WormixFireworkStyle.GoldenWillow,
        WormixFireworkStyle.RedPeony,
    };

    private static readonly WormixFireworkStyle[] DevilGoatSequence =
    {
        WormixFireworkStyle.RedPeony,
        WormixFireworkStyle.BlueChrysanthemum,
        WormixFireworkStyle.Ring,
        WormixFireworkStyle.Palm,
        WormixFireworkStyle.RainbowPeony,
        WormixFireworkStyle.CracklingCrown,
        WormixFireworkStyle.GoldenWillow,
        WormixFireworkStyle.Kaleidoscope,
        WormixFireworkStyle.SilverRain,
        WormixFireworkStyle.CometFan,
        WormixFireworkStyle.RedPeony,
        WormixFireworkStyle.BlueChrysanthemum,
        WormixFireworkStyle.Palm,
        WormixFireworkStyle.Ring,
        WormixFireworkStyle.CracklingCrown,
        WormixFireworkStyle.RainbowPeony,
        WormixFireworkStyle.GoldenWillow,
        WormixFireworkStyle.SilverRain,
        WormixFireworkStyle.Kaleidoscope,
        WormixFireworkStyle.CometFan,
        WormixFireworkStyle.RedPeony,
        WormixFireworkStyle.Ring,
        WormixFireworkStyle.Palm,
        WormixFireworkStyle.BlueChrysanthemum,
    };

    private static void DrawBatteryShow(
        DrawingHandleScreen screen,
        WormixFireworkStyle batteryStyle,
        float age,
        float opacity,
        int seed,
        float left,
        float top,
        float width,
        float height)
    {
        var king = batteryStyle == WormixFireworkStyle.KingOfFire;
        var count = king ? KingBatterySequence.Length : DevilGoatSequence.Length;

        for (var shot = 0; shot < count; shot++)
        {
            var wave = king ? 0 : shot / 6;
            var inWave = king ? shot : shot % 6;
            var launchOffset = king
                ? shot * 1.12f
                : wave * 3.35f + inWave * 0.085f;
            var localAge = age - launchOffset;
            var shotStyle = king ? KingBatterySequence[shot] : DevilGoatSequence[shot];
            if (localAge < 0f || localAge >= WormixFireworkComponent.FlightDuration + BurstDuration(shotStyle))
                continue;

            var random = Hash01(seed * 71 + shot * 37 + 13);
            var horizontal = king
                ? 0.13f + ((shot * 5) % count) / (float) (count - 1) * 0.74f
                : 0.09f + inWave * 0.164f + (wave % 2) * 0.035f;
            var vertical = king
                ? 0.19f + random * 0.19f
                : 0.15f + wave * 0.065f + random * 0.055f;

            var burstPoint = new Vector2(left + width * horizontal, top + height * vertical);
            var launchPoint = new Vector2(burstPoint.X, top + height * 0.94f);
            var shotSeed = seed * 101 + shot * 977;

            if (localAge < WormixFireworkComponent.FlightDuration)
            {
                var progress = localAge / WormixFireworkComponent.FlightDuration;
                DrawRocketFlight(screen, launchPoint, burstPoint, progress, opacity, shotSeed);
                continue;
            }

            var burstAge = localAge - WormixFireworkComponent.FlightDuration;
            DrawBurst(screen, shotStyle, burstPoint, burstAge, opacity, shotSeed, width, height);
            var finale = king ? shot >= 10 : inWave >= 4;
            DrawBatteryAccent(screen, batteryStyle, burstPoint, burstAge, opacity, shotSeed, finale);
        }
    }

    private static void DrawBatteryAccent(
        DrawingHandleScreen screen,
        WormixFireworkStyle batteryStyle,
        Vector2 center,
        float age,
        float opacity,
        int seed,
        bool finale)
    {
        const float lifetime = 4.85f;
        if (age < 0f || age >= lifetime)
            return;

        var fade = Math.Clamp(1f - age / lifetime, 0f, 1f);
        var count = finale ? 172 : 74;
        var rotation = Hash01(seed * 43 + 19) * MathF.Tau;

        for (var i = 0; i < count; i++)
        {
            var random = Hash01(seed * 811 + i * 29);
            var angle = rotation + i * MathF.Tau / count + (random - 0.5f) * 0.07f;
            var speed = (finale ? 180f : 118f) * (0.58f + random * 0.82f);
            var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed;
            var current = ParticlePosition(center, velocity, finale ? 66f : 86f, age);
            var previous = ParticlePosition(center, velocity, finale ? 66f : 86f, MathF.Max(0f, age - 0.12f));
            var color = BatteryColor(batteryStyle, i).WithAlpha(opacity * fade);
            screen.DrawLine(previous, current, color);
            DrawPixelSquare(screen, current, 1.1f + random * (finale ? 1.25f : 0.8f), color);

            if (i % 11 == 0 && age < 1.35f)
            {
                var cross = 2.5f * (1f - age / 1.35f);
                screen.DrawLine(current - new Vector2(cross, 0f), current + new Vector2(cross, 0f), color);
                screen.DrawLine(current - new Vector2(0f, cross), current + new Vector2(0f, cross), color);
            }
        }

        if (age < 0.85f)
        {
            var flash = 1f - age / 0.85f;
            screen.DrawCircle(center, 12f + age * 110f,
                new Color(1f, 0.88f, 0.58f, opacity * flash * 0.34f), false);
            screen.DrawCircle(center, 5f + age * 35f,
                new Color(1f, 0.98f, 0.88f, opacity * flash * 0.6f));
        }

        if (finale && age < 2.1f)
        {
            var ring = 24f + age * 112f;
            screen.DrawCircle(center, ring,
                new Color(0.96f, 0.78f, 1f, opacity * (1f - age / 2.1f) * 0.58f), false);
        }
    }

    private static void DrawRing(DrawingHandleScreen screen, Vector2 center, float age, float opacity, int seed)
    {
        const float lifetime = 3.65f;
        if (age < 0f || age >= lifetime)
            return;

        const int count = 184;
        var fade = Math.Clamp(1f - age / lifetime, 0f, 1f);
        var rotation = Hash01(seed * 31 + 7) * MathF.Tau + age * 0.12f;
        var radius = 16f + age * 91f;
        var previousRadius = 16f + MathF.Max(0f, age - 0.13f) * 91f;

        screen.DrawCircle(center, radius,
            new Color(0.42f, 0.88f, 1f, opacity * fade * 0.6f), false);
        screen.DrawCircle(center, radius * 0.63f,
            new Color(0.9f, 0.37f, 0.92f, opacity * fade * 0.32f), false);

        for (var i = 0; i < count; i++)
        {
            var random = Hash01(seed * 719 + i * 23);
            var angle = rotation + i * MathF.Tau / count;
            var jitter = (random - 0.5f) * 5f;
            var currentRadius = radius + jitter;
            var oldRadius = previousRadius + jitter;
            var current = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * currentRadius;
            var previous = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * oldRadius;
            var color = RingColor(i).WithAlpha(opacity * fade);
            screen.DrawLine(previous, current, color);
            DrawPixelSquare(screen, current, 1.1f + random * 1.3f, color);

            if (i % 8 == 0 && age < 1.2f)
            {
                var spur = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (currentRadius + 10f + random * 12f);
                screen.DrawLine(current, spur, color.WithAlpha(opacity * fade * 0.72f));
                DrawPixelSquare(screen, spur, 1.3f, color);
            }
        }
    }

    private static void DrawPalm(DrawingHandleScreen screen, Vector2 center, float age, float opacity, int seed)
    {
        const float lifetime = 4.9f;
        if (age < 0f || age >= lifetime)
            return;

        const int branches = 11;
        const int sparksPerBranch = 30;
        var fade = Math.Clamp(1f - age / lifetime, 0f, 1f);

        for (var branch = 0; branch < branches; branch++)
        {
            var branchRandom = Hash01(seed * 53 + branch * 17);
            var normalized = branch / (float) (branches - 1);
            var angle = -MathF.PI * 0.93f + normalized * MathF.PI * 0.86f;
            var branchSpeed = 104f + branchRandom * 42f;

            for (var spark = 0; spark < sparksPerBranch; spark++)
            {
                var random = Hash01(seed * 997 + branch * 71 + spark * 19);
                var speedScale = 0.46f + spark / (float) sparksPerBranch * 0.72f;
                var speed = branchSpeed * speedScale * (0.9f + random * 0.22f);
                var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed;
                var current = ParticlePosition(center, velocity, 94f, age);
                var previous = ParticlePosition(center, velocity, 94f, MathF.Max(0f, age - 0.16f));
                var color = (spark % 6 == 0
                    ? new Color(1f, 0.98f, 0.72f)
                    : new Color(1f, 0.64f + random * 0.22f, 0.19f)).WithAlpha(opacity * fade);
                screen.DrawLine(previous, current, color);
                DrawPixelSquare(screen, current, 1.0f + random * 1.25f, color);

                if (spark == sparksPerBranch - 1 && age < 1.1f)
                {
                    screen.DrawCircle(current, 3.2f, color.WithAlpha(opacity * fade * 0.7f));
                    screen.DrawLine(current - new Vector2(4f, 0f), current + new Vector2(4f, 0f), color);
                    screen.DrawLine(current - new Vector2(0f, 4f), current + new Vector2(0f, 4f), color);
                }
            }
        }
    }

    private static void DrawPixelSpray(
        DrawingHandleScreen screen,
        WormixFireworkStyle style,
        Vector2 center,
        float age,
        float opacity,
        int seed)
    {
        var lifetime = BurstDuration(style);
        if (age < 0f || age >= lifetime)
            return;

        var count = style switch
        {
            WormixFireworkStyle.RainbowPeony or WormixFireworkStyle.Kaleidoscope => 112,
            WormixFireworkStyle.Ring => 54,
            WormixFireworkStyle.Palm => 88,
            WormixFireworkStyle.SilverRain or WormixFireworkStyle.GoldenWillow => 96,
            _ => 78,
        };
        var fade = Math.Clamp(1f - age / lifetime, 0f, 1f);
        var rotation = Hash01(seed * 97 + 31) * MathF.Tau;

        for (var i = 0; i < count; i++)
        {
            var random = Hash01(seed * 607 + i * 37);
            var angle = rotation + i * MathF.Tau / count + (random - 0.5f) * 0.28f;
            var speed = 80f + random * 132f;
            var verticalBias = style is WormixFireworkStyle.GoldenWillow or WormixFireworkStyle.SilverRain
                ? 18f
                : 0f;
            var velocity = new Vector2(MathF.Cos(angle) * speed, MathF.Sin(angle) * speed - verticalBias);
            var gravity = style is WormixFireworkStyle.GoldenWillow or WormixFireworkStyle.SilverRain
                ? 106f
                : 54f;
            var current = ParticlePosition(center, velocity, gravity, age);
            var previous = ParticlePosition(center, velocity, gravity, MathF.Max(0f, age - 0.1f));
            var alpha = opacity * fade * (0.58f + random * 0.42f);
            var color = PixelEffectColor(style, i).WithAlpha(alpha);
            screen.DrawLine(previous, current, color.WithAlpha(alpha * 0.62f));
            DrawPixelSquare(screen, current, 1.0f + random * 1.35f, color);

            if (i % 13 == 0 && age < 0.95f)
            {
                var glint = 2.3f * (1f - age / 0.95f);
                screen.DrawLine(current - new Vector2(glint, 0f), current + new Vector2(glint, 0f), color);
                screen.DrawLine(current - new Vector2(0f, glint), current + new Vector2(0f, glint), color);
            }
        }
    }

    private static Color PixelEffectColor(WormixFireworkStyle style, int index)
    {
        return style switch
        {
            WormixFireworkStyle.RedPeony => (index % 4) switch
            {
                0 => new Color(1f, 0.25f, 0.2f),
                1 => new Color(1f, 0.7f, 0.24f),
                2 => new Color(1f, 0.94f, 0.72f),
                _ => new Color(0.96f, 0.42f, 0.28f),
            },
            WormixFireworkStyle.BlueChrysanthemum => (index % 4) switch
            {
                0 => new Color(0.2f, 0.58f, 1f),
                1 => new Color(0.48f, 0.85f, 1f),
                2 => new Color(0.94f, 0.99f, 1f),
                _ => new Color(0.45f, 0.52f, 1f),
            },
            WormixFireworkStyle.GoldenWillow or WormixFireworkStyle.Palm =>
                index % 3 == 0 ? new Color(1f, 0.97f, 0.68f) : new Color(1f, 0.68f, 0.2f),
            WormixFireworkStyle.Ring => RingColor(index),
            WormixFireworkStyle.CometFan => CometColor(index),
            WormixFireworkStyle.CracklingCrown => index % 2 == 0
                ? new Color(1f, 0.36f, 0.12f)
                : new Color(1f, 0.92f, 0.62f),
            WormixFireworkStyle.SilverRain => index % 3 == 0
                ? new Color(0.78f, 0.94f, 1f)
                : new Color(0.98f, 1f, 1f),
            _ => RainbowColor(index + 3),
        };
    }

    private static Color RingColor(int index)
    {
        return (index % 4) switch
        {
            0 => new Color(0.25f, 0.9f, 1f),
            1 => new Color(0.84f, 0.38f, 1f),
            2 => new Color(1f, 0.5f, 0.82f),
            _ => new Color(0.95f, 0.96f, 1f),
        };
    }

    private static Color BatteryColor(WormixFireworkStyle style, int index)
    {
        return style == WormixFireworkStyle.KingOfFire
            ? RainbowColor(index + 2)
            : KaleidoscopeColor(index + 1);
    }

    private static void DrawPixelSquare(DrawingHandleScreen screen, Vector2 point, float radius, Color color)
    {
        screen.DrawRect(
            new UIBox2(point.X - radius, point.Y - radius, point.X + radius, point.Y + radius),
            color);
    }
}
