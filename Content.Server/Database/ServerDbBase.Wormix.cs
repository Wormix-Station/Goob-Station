// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Robust.Shared.Network;

namespace Content.Server.Database;

public abstract partial class ServerDbBase
{
    public async Task<int> GetEdisBalanceAsync(NetUserId userId, CancellationToken cancel = default)
    {
        await using var db = await GetDb(cancel);

        var balance = await db.DbContext.EdisBalances
            .SingleOrDefaultAsync(b => b.PlayerUserId == userId.UserId, cancel);

        return balance?.Balance ?? 0;
    }

    public async Task SetEdisBalanceAsync(NetUserId userId, int balance)
    {
        await using var db = await GetDb();

        var entry = await db.DbContext.EdisBalances
            .SingleOrDefaultAsync(b => b.PlayerUserId == userId.UserId);

        if (entry == null)
        {
            db.DbContext.EdisBalances.Add(new EdisBalance
            {
                PlayerUserId = userId.UserId,
                Balance = balance,
            });
        }
        else
        {
            entry.Balance = balance;
        }

        await db.DbContext.SaveChangesAsync();
    }
}
