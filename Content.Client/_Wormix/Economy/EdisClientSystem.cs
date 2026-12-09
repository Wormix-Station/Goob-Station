// SPDX-License-Identifier: MIT

using Content.Shared._Wormix.Economy;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Shared.Player;

namespace Content.Client._Wormix.Economy;

/// <summary>
/// Client system feeding the Edis balance HUD widget from the networked wallet component.
/// </summary>
public sealed class EdisClientSystem : EntitySystem
{
    [Dependency] private readonly IPlayerManager _player = default!;
    [Dependency] private readonly IUserInterfaceManager _ui = default!;

    private int? _lastBalance;

    public event Action<int>? BalanceChanged;

    public int? LastBalance => _lastBalance;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<EdisWalletComponent, AfterAutoHandleStateEvent>(OnWalletState);
        SubscribeLocalEvent<LocalPlayerAttachedEvent>(OnPlayerAttached);
        SubscribeNetworkEvent<EdisBalanceStateEvent>(OnBalanceState);
    }

    private void OnBalanceState(EdisBalanceStateEvent args)
    {
        SetBalance(args.Balance);
    }

    private void OnWalletState(Entity<EdisWalletComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        if (_player.LocalEntity != ent.Owner)
            return;

        SetBalance(ent.Comp.Balance);
    }

    private void OnPlayerAttached(LocalPlayerAttachedEvent args)
    {
        if (_lastBalance == null)
            return;

        if (TryComp<EdisWalletComponent>(args.Entity, out var wallet))
            SetBalance(wallet.Balance);
    }

    private void SetBalance(int balance)
    {
        _lastBalance = balance;
        BalanceChanged?.Invoke(balance);

        if (_ui.GetActiveUIWidgetOrNull<EdisBalanceWidget>() is { } widget)
            widget.SetBalance(balance);
    }
}
