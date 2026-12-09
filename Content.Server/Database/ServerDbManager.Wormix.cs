// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Threading;
using System.Threading.Tasks;
using Robust.Shared.Network;

namespace Content.Server.Database;

public partial interface IServerDbManager
{
    Task<int> GetEdisBalanceAsync(NetUserId userId, CancellationToken cancel = default);

    Task SetEdisBalanceAsync(NetUserId userId, int balance);
}

public sealed partial class ServerDbManager
{
    public Task<int> GetEdisBalanceAsync(NetUserId userId, CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetEdisBalanceAsync(userId, cancel));
    }

    public Task SetEdisBalanceAsync(NetUserId userId, int balance)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.SetEdisBalanceAsync(userId, balance));
    }
}
