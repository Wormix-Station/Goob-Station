// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Threading;
using System.Threading.Tasks;
using Robust.Shared.Network;

namespace Content.Server.Database;

public partial interface IServerDbManager
{
    Task<int> GetEdisBalanceAsync(NetUserId userId, CancellationToken cancel = default);

    Task SetEdisBalanceAsync(NetUserId userId, int balance);

    Task<(string RewardId, double RemainingSeconds)?> GetOocColorRentAsync(
        NetUserId userId, CancellationToken cancel = default);

    Task SaveOocColorRentAsync(NetUserId userId, string? rewardId, double? remainingSeconds);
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

    public Task<(string RewardId, double RemainingSeconds)?> GetOocColorRentAsync(
        NetUserId userId, CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetOocColorRentAsync(userId, cancel));
    }

    public Task SaveOocColorRentAsync(NetUserId userId, string? rewardId, double? remainingSeconds)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.SaveOocColorRentAsync(userId, rewardId, remainingSeconds));
    }
}
