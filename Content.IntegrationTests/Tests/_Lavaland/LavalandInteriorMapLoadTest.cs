// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Lavaland;

[TestFixture]
[Category("MapTests")]
public sealed class LavalandInteriorMapLoadTest
{
    [Test]
    public async Task LoadInteriorMap()
    {
        await using var pair = await PoolManager.GetServerClient();

        var server = pair.Server;
        var mapLoader = server.System<MapLoaderSystem>();
        var mapPath = new ResPath("/Maps/_Lavaland/Lavaland/Dungeon/lavaland_interior.yml");

        await server.WaitAssertion(() =>
        {
            Assert.That(mapLoader.TryLoadMap(mapPath, out var map, out var grids), Is.True);
            Assert.That(map, Is.Not.Null);
            Assert.That(grids, Is.Not.Null);
            Assert.That(grids, Is.Not.Empty);
        });

        await pair.CleanReturnAsync();
    }
}
