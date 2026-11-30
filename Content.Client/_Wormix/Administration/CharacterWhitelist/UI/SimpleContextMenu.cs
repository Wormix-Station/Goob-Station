using System.Numerics;
using Content.Client.ContextMenu.UI;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._Wormix.Administration.CharacterWhitelist.UI;

// Context menu in the same style as the ahelp player list menu: the same ContextMenuPopup
// used by verb/entity menus. Opens at a given position, closes on item click or outside click.
public static class SimpleContextMenu
{
    public static void Open(Control owner, Vector2 position, params (string Text, Action OnPressed)[] items)
    {
        var ui = owner.UserInterfaceManager;
        var controller = ui.GetUIController<ContextMenuUIController>();

        var menu = new ContextMenuPopup(controller, null);

        foreach (var (text, action) in items)
        {
            var element = new ContextMenuElement(text);
            element.OnPressed += _ =>
            {
                menu.Close();
                action();
            };
            controller.AddElement(menu, element);
        }

        // Our menu must be on top of the controller stack, otherwise the controller hover logic
        // (CloseSubMenus) would pop the verb menu RootMenu when hovering over our items.
        controller.Menus.Push(menu);
        menu.OnPopupHide += () =>
        {
            if (controller.Menus.TryPeek(out var top) && ReferenceEquals(top, menu))
                controller.Menus.Pop();
            ui.ModalRoot.RemoveChild(menu);
        };

        menu.SetPositionLast();
        menu.Open(UIBox2.FromDimensions(position, Vector2.One));
    }
}
