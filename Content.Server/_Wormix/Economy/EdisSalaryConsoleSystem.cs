// SPDX-License-Identifier: MIT

using Content.Server._Wormix.Economy;
using Content.Shared._Wormix.Economy;
using Content.Shared.Access.Components;
using Content.Shared.Chat;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Mind;
using Content.Server.Popups;
using Content.Shared.Popups;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Wormix.Economy;

public sealed class EdisSalaryConsoleSystem : SharedEdisSalaryConsoleSystem
{
    [Dependency] private readonly EdisSystem _edis = default!;
    [Dependency] private readonly ItemSlotsSystem _itemSlots = default!;
    [Dependency] private readonly SharedUserInterfaceSystem _ui = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly ISharedPlayerManager _player = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedChatSystem _chat = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly SharedJobSystem _jobs = default!;
    [Dependency] private readonly IPrototypeManager _prototypeManager = default!;

    private readonly Dictionary<NetUserId, List<(Entity<EdisSalaryConsoleComponent> Console, EntityUid Actor)>> _open = new();

    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<EdisSalaryConsoleComponent>(EdisSalaryConsoleUiKey.Key, subs =>
        {
            subs.Event<EdisClaimMessage>(OnClaim);
        });

        SubscribeLocalEvent<EdisSalaryConsoleComponent, BoundUIOpenedEvent>(OnBuiOpened);
        SubscribeLocalEvent<EdisSalaryConsoleComponent, BoundUIClosedEvent>(OnBuiClosed);
        SubscribeLocalEvent<EdisSalaryConsoleComponent, EntInsertedIntoContainerMessage>(OnSlotChanged);
        SubscribeLocalEvent<EdisSalaryConsoleComponent, EntRemovedFromContainerMessage>(OnSlotChanged);
        SubscribeLocalEvent<EdisBalanceChangedEvent>(OnBalanceChanged);
    }

    private void OnBuiOpened(Entity<EdisSalaryConsoleComponent> entity, ref BoundUIOpenedEvent args)
    {
        UpdateUiState(entity, args.Actor);

        if (_player.TryGetSessionByEntity(args.Actor, out var session))
            TrackConsole(session.UserId, entity, args.Actor);
    }

    private void OnBuiClosed(Entity<EdisSalaryConsoleComponent> entity, ref BoundUIClosedEvent args)
    {
        if (!args.UiKey.Equals(EdisSalaryConsoleUiKey.Key))
            return;

        if (!_player.TryGetSessionByEntity(args.Actor, out var session))
            return;

        if (!_open.TryGetValue(session.UserId, out var list))
            return;

        var actor = args.Actor; // Wormix: copy out of ref arg before lambda
        list.RemoveAll(pair => pair.Console.Owner == entity.Owner && pair.Actor == actor);
        if (list.Count == 0)
            _open.Remove(session.UserId);
    }

    private void TrackConsole(NetUserId userId, Entity<EdisSalaryConsoleComponent> entity, EntityUid actor)
    {
        if (!_open.TryGetValue(userId, out var list))
            _open[userId] = list = new();

        list.Add((entity, actor));
    }

    private void OnBalanceChanged(EdisBalanceChangedEvent ev)
    {
        if (!_open.TryGetValue(ev.UserId, out var list))
            return;

        foreach (var (console, actor) in list)
        {
            if (EntityManager.EntityExists(console))
                UpdateUiState(console, actor);
        }
    }

    private void OnSlotChanged(Entity<EdisSalaryConsoleComponent> entity, ref EntInsertedIntoContainerMessage args)
    {
        RefreshState(entity);
    }

    private void OnSlotChanged(Entity<EdisSalaryConsoleComponent> entity, ref EntRemovedFromContainerMessage args)
    {
        RefreshState(entity);
    }

    private void RefreshState(Entity<EdisSalaryConsoleComponent> entity)
    {
        foreach (var actor in _ui.GetActors((entity.Owner, default(UserInterfaceComponent?)), EdisSalaryConsoleUiKey.Key))
        {
            UpdateUiState(entity, actor);
        }
    }

    private void UpdateUiState(Entity<EdisSalaryConsoleComponent> entity, EntityUid actor)
    {
        _ui.SetUiState((entity.Owner, default(UserInterfaceComponent?)), EdisSalaryConsoleUiKey.Key, BuildUiState(entity, actor));
    }

    private EdisSalaryConsoleBoundUserInterfaceState BuildUiState(Entity<EdisSalaryConsoleComponent> entity, EntityUid actor)
    {
        var card = _itemSlots.GetItemOrNull(entity, EdisSalaryConsoleComponent.IdCardSlotId);
        string? cardName = null;
        string? jobTitle = null;
        string? jobIcon = null;
        if (card != null && TryComp<IdCardComponent>(card, out var idCard))
        {
            cardName = idCard.FullName;
            jobTitle = idCard.LocalizedJobTitle;
            jobIcon = idCard.JobIcon.Id;
        }

        var balance = 0;
        if (_player.TryGetSessionByEntity(actor, out var session))
            balance = _edis.GetBalance(session.UserId);

        var bonusPercent = GetBonusPercent(entity, actor, out var active);

        return new EdisSalaryConsoleBoundUserInterfaceState(
            card != null,
            cardName,
            jobTitle,
            _edis.ProjectSalary(entity.Comp.Salary, bonusPercent),
            balance,
            active,
            jobIcon);
    }

    private int GetBonusPercent(Entity<EdisSalaryConsoleComponent> entity, EntityUid player, out List<EdisSalaryBonusInfo> active)
    {
        active = new List<EdisSalaryBonusInfo>();

        // Bonuses come from the claimer's mind, not the inserted card: the card is only the claim ticket.
        _mind.TryGetMind(player, out var mindId, out _);
        if (!_jobs.MindTryGetJobId(mindId, out var jobId) || jobId == null)
            return 0;

        // JobPrototype has no department list; departments are the ones that list this job.
        var jobDepartments = new HashSet<ProtoId<DepartmentPrototype>>();
        foreach (var department in _prototypeManager.EnumeratePrototypes<DepartmentPrototype>())
        {
            if (department.Roles.Contains(jobId.Value))
                jobDepartments.Add(department.ID);
        }

        var percent = 0;
        foreach (var bonus in entity.Comp.Bonuses)
        {
            // Job bonus and department bonus both match against the claimer's job.
            var match = bonus.Job != null
                ? bonus.Job.Value == jobId.Value
                : jobDepartments.Contains(bonus.Department);

            if (!match)
                continue;

            active.Add(new EdisSalaryBonusInfo(bonus.Name, bonus.Percent));
            percent += bonus.Percent; // Wormix: stack all matching bonuses so UI matches the payout
        }

        return percent;
    }

    private void OnClaim(Entity<EdisSalaryConsoleComponent> entity, ref EdisClaimMessage args)
    {
        var actor = args.Actor;
        var card = _itemSlots.GetItemOrNull(entity, EdisSalaryConsoleComponent.IdCardSlotId);
        if (card == null)
            return;

        var success = _edis.TryClaimSalary(actor, entity.Comp.Salary, GetBonusPercent(entity, actor, out _), out var paid, out var alreadyClaimed);
        if (success)
        {
            _popup.PopupEntity(Loc.GetString("edis-salary-claim-success", ("amount", paid)), actor, actor);
            _audio.PlayPvs(new SoundPathSpecifier("/Audio/Effects/kaching.ogg"), entity);
            _chat.TrySendInGameICMessage(entity, Loc.GetString("edis-speech-" + _random.Next(1, 7)), InGameICChatType.Speak, hideChat: false, hideLog: true, ignoreActionBlocker: true);

            // Consume the card only on a successful payout.
            if (_itemSlots.TryEject(entity, entity.Comp.IdSlot, actor, out var ejected, doAfter: false))
                QueueDel(ejected.Value);
        }
        else
        {
            _popup.PopupEntity(Loc.GetString(alreadyClaimed ? "edis-salary-claim-already" : "edis-salary-claim-no-mind"), actor, actor);
        }

        RefreshState(entity);
    }
}
