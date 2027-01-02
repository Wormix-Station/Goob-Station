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
        if (batteryStyle is WormixFireworkStyle.PrismaticCascade
            or WormixFireworkStyle.DragonSpiral
            or WormixFireworkStyle.AuroraFan)
        {
            DrawAdvancedBatteryShow(screen, batteryStyle, age, opacity, seed, left, top, width, height);
            return;
        }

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

    private static void DrawAdvancedBatteryShow(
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
        var count = batteryStyle switch
        {
            WormixFireworkStyle.PrismaticCascade => 10,
            WormixFireworkStyle.DragonSpiral => 12,
            _ => 9,
        };
        var interval = batteryStyle switch
        {
            WormixFireworkStyle.PrismaticCascade => 0.62f,
            WormixFireworkStyle.DragonSpiral => 0.54f,
            _ => 0.48f,
        };

        for (var shot = 0; shot < count; shot++)
        {
            var shotAge = age - shot * interval;
            if (shotAge < 0f || shotAge >= WormixFireworkComponent.FlightDuration + 6f)
                continue;

            var side = shot % 2 == 0 ? 1f : -1f;
            var angle = batteryStyle switch
            {
                WormixFireworkStyle.PrismaticCascade => shot % 3 == 0 ? 45f : 60f,
                WormixFireworkStyle.DragonSpiral => shot % 2 == 0 ? 60f : 45f,
                _ => shot % 3 == 0 ? 45f : 60f,
            };
            var startX = batteryStyle switch
            {
                WormixFireworkStyle.PrismaticCascade => side > 0f ? 0.105f : 0.895f,
                WormixFireworkStyle.DragonSpiral => side > 0f ? 0.075f : 0.925f,
                _ => 0.5f,
            };
            var start = new Vector2(left + width * startX, top + height * 0.94f);
            var burstHeight = 0.19f + (shot % 4) * 0.047f;
            var destinationY = top + height * burstHeight;
            var rise = start.Y - destinationY;
            var horizontalDistance = rise / MathF.Tan(angle * MathF.PI / 180f);
            var curve = batteryStyle == WormixFireworkStyle.DragonSpiral
                ? MathF.Sin(shot * 0.92f) * width * 0.065f
                : batteryStyle == WormixFireworkStyle.AuroraFan
                    ? MathF.Sin(shot * 0.74f) * width * 0.018f
                    : 0f;
            var destinationX = batteryStyle == WormixFireworkStyle.AuroraFan
                ? start.X + side * horizontalDistance * (0.76f + (shot % 3) * 0.08f)
                : start.X + side * horizontalDistance + curve;
            destinationX = Math.Clamp(destinationX, left + width * 0.075f, left + width * 0.925f);
            var destination = new Vector2(destinationX, destinationY);
            var shotSeed = seed * 101 + shot * 977;
            var shotStyle = AdvancedShotStyle(batteryStyle, shot);

            if (shotAge < WormixFireworkComponent.FlightDuration)
            {
                var progress = shotAge / WormixFireworkComponent.FlightDuration;
                DrawAngledRocketFlight(screen, start, destination, progress, opacity, shotSeed, curve);
                continue;
            }

            var burstAge = shotAge - WormixFireworkComponent.FlightDuration;
            DrawBurst(screen, shotStyle, destination, burstAge, opacity, shotSeed, width, height);
            DrawCascadeSatellites(screen, batteryStyle, destination, burstAge, opacity, shotSeed);
        }
    }

    private static WormixFireworkStyle AdvancedShotStyle(WormixFireworkStyle batteryStyle, int shot)
    {
        return batteryStyle switch
        {
            WormixFireworkStyle.PrismaticCascade => (shot % 6) switch
            {
                0 => WormixFireworkStyle.RainbowPeony,
                1 => WormixFireworkStyle.Ring,
                2 => WormixFireworkStyle.BlueChrysanthemum,
                3 => WormixFireworkStyle.Kaleidoscope,
                4 => WormixFireworkStyle.CracklingCrown,
                _ => WormixFireworkStyle.SilverRain,
            },
            WormixFireworkStyle.DragonSpiral => shot % 6 switch
            {
                0 => WormixFireworkStyle.Palm,
                1 => WormixFireworkStyle.CracklingCrown,
                2 => WormixFireworkStyle.RedPeony,
                3 => WormixFireworkStyle.GoldenWillow,
                4 => WormixFireworkStyle.Kaleidoscope,
                _ => WormixFireworkStyle.RainbowPeony,
            },
            _ => (shot % 5) switch
            {
                0 => WormixFireworkStyle.BlueChrysanthemum,
                1 => WormixFireworkStyle.Kaleidoscope,
                2 => WormixFireworkStyle.SilverRain,
                3 => WormixFireworkStyle.Ring,
                _ => WormixFireworkStyle.RainbowPeony,
            },
        };
    }

    private static void DrawAngledRocketFlight(
        DrawingHandleScreen screen,
        Vector2 start,
        Vector2 destination,
        float progress,
        float opacity,
        int seed,
        float curve)
    {
        var control = (start + destination) * 0.5f + new Vector2(curve * 0.32f, 0f);
        var rocket = QuadraticPoint(start, control, destination, progress);

        for (var i = 0; i < 15; i++)
        {
            var tailProgress = MathF.Max(0f, progress - i * 0.04f);
            var previousProgress = MathF.Max(0f, tailProgress - 0.04f);
            var from = QuadraticPoint(start, control, destination, previousProgress);
            var to = QuadraticPoint(start, control, destination, tailProgress);
            var alpha = opacity * (1f - i / 16f);
            screen.DrawLine(from, to, new Color(1f, 0.52f, 0.2f, alpha));
            screen.DrawCircle(to, 1.15f + (8 - Math.Min(i, 8)) * 0.16f,
                new Color(1f, 0.72f, 0.34f, alpha * 0.82f));
        }

        screen.DrawCircle(rocket, 14f, new Color(1f, 0.34f, 0.08f, opacity * 0.22f));
        screen.DrawCircle(rocket, 7f, new Color(1f, 0.67f, 0.22f, opacity * 0.88f));
        screen.DrawCircle(rocket, 3f, new Color(1f, 0.99f, 0.82f, opacity));

        for (var i = 0; i < 4; i++)
        {
            var side = (Hash01(seed * 19 + i) - 0.5f) * 13f;
            var spark = rocket + new Vector2(side, 5f + Hash01(seed * 23 + i) * 12f);
            screen.DrawCircle(spark, 1.2f, new Color(1f, 0.62f, 0.24f, opacity * 0.72f));
        }
    }

    private static Vector2 QuadraticPoint(Vector2 start, Vector2 control, Vector2 end, float t)
    {
        var inverse = 1f - t;
        return inverse * inverse * start + 2f * inverse * t * control + t * t * end;
    }

    private static void DrawCascadeSatellites(
        DrawingHandleScreen screen,
        WormixFireworkStyle batteryStyle,
        Vector2 center,
        float age,
        float opacity,
        int seed)
    {
        const int satelliteCount = 7;
        const float travelDuration = 0.42f;

        for (var i = 0; i < satelliteCount; i++)
        {
            var delay = 0.28f + (i % 3) * 0.075f;
            var satelliteAge = age - delay;
            if (satelliteAge < 0f || satelliteAge >= travelDuration + 1.12f)
                continue;

            var angle = Hash01(seed * 31 + i * 17) * MathF.Tau + i * MathF.Tau / satelliteCount;
            var speed = 64f + Hash01(seed * 43 + i * 29) * 29f;
            var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed;
            var travelAge = MathF.Min(satelliteAge, travelDuration);
            var satellite = ParticlePosition(center, velocity, 26f, travelAge);
            var color = AdvancedBatteryColor(batteryStyle, i);

            if (satelliteAge < travelDuration)
            {
                var previous = ParticlePosition(center, velocity, 26f,
                    MathF.Max(0f, travelAge - 0.12f));
                var alpha = opacity * (1f - satelliteAge / (travelDuration + 0.2f));
                screen.DrawLine(previous, satellite, color.WithAlpha(alpha));
                DrawPixelSquare(screen, satellite, 1.35f, color.WithAlpha(alpha));
                continue;
            }

            var miniBurstAge = satelliteAge - travelDuration;
            DrawRadial(
                screen,
                satellite,
                miniBurstAge,
                opacity * 0.76f,
                seed + i * 137,
                25,
                37f + i % 3 * 5f,
                23f,
                1.12f,
                color,
                new Color(1f, 0.98f, 0.86f),
                true);
            DrawSmokePuffs(screen, satellite, miniBurstAge, opacity * 0.48f, seed + i * 151);
        }
    }

    private static Color AdvancedBatteryColor(WormixFireworkStyle batteryStyle, int index)
    {
        return batteryStyle switch
        {
            WormixFireworkStyle.PrismaticCascade => RainbowColor(index * 2 + 3),
            WormixFireworkStyle.DragonSpiral => (index % 4) switch
            {
                0 => new Color(1f, 0.35f, 0.63f),
                1 => new Color(0.72f, 0.39f, 1f),
                2 => new Color(1f, 0.72f, 0.28f),
                _ => new Color(1f, 0.96f, 0.88f),
            },
            _ => (index % 4) switch
            {
                0 => new Color(0.23f, 1f, 0.72f),
                1 => new Color(0.25f, 0.83f, 1f),
                2 => new Color(0.72f, 1f, 0.9f),
                _ => new Color(0.96f, 1f, 1f),
            },
        };
    }

    private static void DrawSmokePuffs(
        DrawingHandleScreen screen,
        Vector2 center,
        float age,
        float opacity,
        int seed)
    {
        const float startDelay = 0.2f;
        const float lifetime = 2.65f;
        var smokeAge = age - startDelay;
        if (smokeAge < 0f || smokeAge >= lifetime)
            return;

        var fade = Math.Clamp(1f - smokeAge / lifetime, 0f, 1f);
        for (var i = 0; i < 7; i++)
        {
            var random = Hash01(seed * 59 + i * 31);
            var drift = smokeAge * (8f + random * 12f);
            var side = (random - 0.5f) * (18f + i * 2.5f);
            var puff = center + new Vector2(side, -drift + (i - 3) * 3f);
            var radius = 4f + random * 5f + smokeAge * (2.1f + random);
            var alpha = opacity * fade * 0.105f;
            screen.DrawCircle(puff, radius * 1.75f,
                new Color(0.38f, 0.45f, 0.56f, alpha * 0.52f));
            screen.DrawCircle(puff + new Vector2(1f, -1.5f), radius,
                new Color(0.58f, 0.63f, 0.72f, alpha));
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
