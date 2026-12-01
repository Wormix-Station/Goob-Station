// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Preferences.Managers;
using Content.Server._Wormix.OocColor;
using Content.Shared._Wormix.OocColor;
using Robust.Shared.Maths;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.IntegrationTests.Tests._Wormix;

/// <summary>
/// Checks that OOC color selection only stores unlocked rewards and that an
/// empty reward id clears the selection.
/// </summary>
[TestFixture]
public sealed class OocColorSelectTest
{
    private static readonly Color FreeColor = Color.FromHex("#11AA22FF");
    private static readonly Color LockedColor = Color.FromHex("#334455FF");

    [TestPrototypes]
    private const string Prototypes = @"
- type: oocColorReward
  id: TestOocColorFree
  name: ooc-color-window-title
  color: '#11AA22FF'

- type: oocColorReward
  id: TestOocColorLocked
  name: ooc-color-window-title
  color: '#334455FF'
  conditions:
  - !type:OocColorTotalHours
    hours: 99999h";

    [Test]
    public async Task SelectGating()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { InLobby = true });
        var server = pair.Server;
        var user = pair.Client.User!.Value;
        var prefs = server.ResolveDependency<IServerPreferencesManager>();
        var session = server.ResolveDependency<ISharedPlayerManager>().GetSessionById(user);
        var system = server.System<OocColorSystem>();

        // Unlocked reward (no conditions) is stored.
        await server.WaitPost(() => system.SelectAsync(session, "TestOocColorFree"));
        await pair.RunTicksSync(5);
        Assert.That(prefs.GetPreferences(user).OocColor, Is.EqualTo(FreeColor));

        // Locked reward (impossible playtime) is rejected, the old color stays.
        await server.WaitPost(() => system.SelectAsync(session, "TestOocColorLocked"));
        await pair.RunTicksSync(5);
        Assert.That(prefs.GetPreferences(user).OocColor, Is.EqualTo(FreeColor));

        // Unknown reward id is rejected as well.
        await server.WaitPost(() => system.SelectAsync(session, "TestOocColorMissing"));
        await pair.RunTicksSync(5);
        Assert.That(prefs.GetPreferences(user).OocColor, Is.EqualTo(FreeColor));

        // Empty reward id clears the selection.
        await server.WaitPost(() => system.SelectAsync(session, string.Empty));
        await pair.RunTicksSync(5);
        Assert.That(prefs.GetPreferences(user).OocColor, Is.Null);

        await pair.CleanReturnAsync();
    }
}
