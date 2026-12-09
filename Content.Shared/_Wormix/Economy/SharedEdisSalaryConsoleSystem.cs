// SPDX-License-Identifier: MIT

using Content.Shared.Containers.ItemSlots;
using JetBrains.Annotations;

namespace Content.Shared._Wormix.Economy;

[UsedImplicitly]
public abstract class SharedEdisSalaryConsoleSystem : EntitySystem
{
    [Dependency] private readonly ItemSlotsSystem _itemSlots = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<EdisSalaryConsoleComponent, ComponentInit>(OnComponentInit);
        SubscribeLocalEvent<EdisSalaryConsoleComponent, ComponentRemove>(OnComponentRemove);
    }

    private void OnComponentInit(Entity<EdisSalaryConsoleComponent> entity, ref ComponentInit args)
    {
        _itemSlots.AddItemSlot(entity, EdisSalaryConsoleComponent.IdCardSlotId, entity.Comp.IdSlot);
    }

    private void OnComponentRemove(Entity<EdisSalaryConsoleComponent> entity, ref ComponentRemove args)
    {
        _itemSlots.RemoveItemSlot(entity, entity.Comp.IdSlot);
    }
}
