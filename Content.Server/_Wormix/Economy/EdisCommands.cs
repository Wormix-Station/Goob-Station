// SPDX-FileCopyrightText: 2026 FelixOnly <62942680+felixonly@users.noreply.github.com>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Server.Player;
using Robust.Shared.Console;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;

namespace Content.Server._Wormix.Economy;

[AdminCommand(AdminFlags.Host)]
public sealed class EdisGetBalanceCommand : IConsoleCommand
{
    [Dependency] private readonly IEntityManager _entities = default!;

    public string Command => "edisbalance";
    public string Description => Loc.GetString("edis-cmd-balance-desc");
    public string Help => Loc.GetString("edis-cmd-balance-help");

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number"));
            return;
        }

        var plyMgr = IoCManager.Resolve<IPlayerManager>();
        if (!plyMgr.TryGetUserId(args[0], out var targetPlayer))
        {
            shell.WriteError(Loc.GetString("edis-cmd-error-player"));
            return;
        }

        var balance = _entities.EntitySysManager.GetEntitySystem<EdisSystem>().GetBalance(targetPlayer);
        shell.WriteLine(Loc.GetString("edis-cmd-return", ("player", args[0]), ("balance", balance)));
    }

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length switch
        {
            1 => CompletionResult.FromHintOptions(CompletionHelper.SessionNames(), Loc.GetString("edis-cmd-completion-1")),
            _ => CompletionResult.Empty
        };
    }
}

[AdminCommand(AdminFlags.Host)]
public sealed class EdisGiveBalanceCommand : IConsoleCommand
{
    [Dependency] private readonly IEntityManager _entities = default!;

    public string Command => "edisgive";
    public string Description => Loc.GetString("edis-cmd-give-desc");
    public string Help => Loc.GetString("edis-cmd-give-help");

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 2)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number"));
            return;
        }

        var plyMgr = IoCManager.Resolve<IPlayerManager>();
        if (!plyMgr.TryGetUserId(args[0], out var targetPlayer))
        {
            shell.WriteError(Loc.GetString("edis-cmd-error-player"));
            return;
        }

        if (!int.TryParse(args[1], out var amount) || amount <= 0)
        {
            shell.WriteError(Loc.GetString("edis-cmd-error-amount"));
            return;
        }

        var edis = _entities.EntitySysManager.GetEntitySystem<EdisSystem>();
        if (!edis.TryGetBalance(targetPlayer, out var current))
        {
            shell.WriteError(Loc.GetString("edis-cmd-error-loading"));
            return;
        }

        var balance = (int)Math.Min((long)current + amount, int.MaxValue);
        edis.SetBalance(targetPlayer, balance);
        shell.WriteLine(Loc.GetString("edis-cmd-return", ("player", args[0]), ("balance", balance)));
    }

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length switch
        {
            1 => CompletionResult.FromHintOptions(CompletionHelper.SessionNames(), Loc.GetString("edis-cmd-completion-1")),
            2 => CompletionResult.FromHint(Loc.GetString("edis-cmd-completion-2")),
            _ => CompletionResult.Empty
        };
    }
}

[AdminCommand(AdminFlags.Host)]
public sealed class EdisTakeBalanceCommand : IConsoleCommand
{
    [Dependency] private readonly IEntityManager _entities = default!;

    public string Command => "edistake";
    public string Description => Loc.GetString("edis-cmd-take-desc");
    public string Help => Loc.GetString("edis-cmd-take-help");

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 2)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number"));
            return;
        }

        var plyMgr = IoCManager.Resolve<IPlayerManager>();
        if (!plyMgr.TryGetUserId(args[0], out var targetPlayer))
        {
            shell.WriteError(Loc.GetString("edis-cmd-error-player"));
            return;
        }

        if (!int.TryParse(args[1], out var amount) || amount <= 0)
        {
            shell.WriteError(Loc.GetString("edis-cmd-error-amount"));
            return;
        }

        var edis = _entities.EntitySysManager.GetEntitySystem<EdisSystem>();
        if (!edis.TryGetBalance(targetPlayer, out var current))
        {
            shell.WriteError(Loc.GetString("edis-cmd-error-loading"));
            return;
        }

        var balance = Math.Max(0, current - amount);
        edis.SetBalance(targetPlayer, balance);
        shell.WriteLine(Loc.GetString("edis-cmd-return", ("player", args[0]), ("balance", balance)));
    }

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length switch
        {
            1 => CompletionResult.FromHintOptions(CompletionHelper.SessionNames(), Loc.GetString("edis-cmd-completion-1")),
            2 => CompletionResult.FromHint(Loc.GetString("edis-cmd-completion-2")),
            _ => CompletionResult.Empty
        };
    }
}
