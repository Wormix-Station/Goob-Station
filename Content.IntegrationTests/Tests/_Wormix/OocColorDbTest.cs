// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Database;
using Content.Shared.Preferences;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Robust.Shared.Configuration;
using Robust.Shared.Log;
using Robust.Shared.Maths;
using Robust.Shared.Network;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Tests._Wormix;

/// <summary>
/// Persistence-level checks for the personal OOC color stored on <see cref="Preference"/>.
/// </summary>
[TestFixture]
public sealed class OocColorDbTest
{
    private static ServerDbSqlite GetDb(RobustIntegrationTest.ServerIntegrationInstance server)
    {
        var cfg = server.ResolveDependency<IConfigurationManager>();
        var opsLog = server.ResolveDependency<ILogManager>().GetSawmill("db.ops");
        var builder = new DbContextOptionsBuilder<SqliteServerDbContext>();
        var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();
        builder.UseSqlite(conn);
        return new ServerDbSqlite(() => builder.Options, true, cfg, true, opsLog);
    }

    [Test]
    public async Task SaveColorForUserWithoutRowDoesNotThrow()
    {
        var pair = await PoolManager.GetServerClient();
        var db = GetDb(pair.Server);
        var user = new NetUserId(Guid.NewGuid());

        // Guests without persisted preferences have no preference row; saving must be a no-op, not a crash.
        Assert.DoesNotThrowAsync(async () => await db.SaveOocColorAsync(user, Color.Red));
        Assert.That(await db.GetPlayerPreferencesAsync(user), Is.Null);

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SaveColorRoundTrip()
    {
        var pair = await PoolManager.GetServerClient();
        var db = GetDb(pair.Server);
        var user = new NetUserId(Guid.NewGuid());
        await db.InitPrefsAsync(user, new HumanoidCharacterProfile());

        var color = Color.FromHex("#11AA22");
        await db.SaveOocColorAsync(user, color);
        var prefs = await db.GetPlayerPreferencesAsync(user);
        Assert.That(prefs!.OocColor, Is.EqualTo(color));

        await db.SaveOocColorAsync(user, null);
        prefs = await db.GetPlayerPreferencesAsync(user);
        Assert.That(prefs!.OocColor, Is.Null);

        await pair.CleanReturnAsync();
    }
}
