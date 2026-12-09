/*
 * FILE: InventorySlotView.cs
 * OWNER: Member 1 (inventory milestone)
 * OOP PILLAR: Supporting
 * PURPOSE: One 16x16 inventory box on the HUD: the item's Icon if it has one, otherwise a colored square with the item's
 *          first letter (placeholder until there is item art). Gold border when selected; empty slots show their key number.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Created by: HudController (InventorySlots bar). Reads: Item.Icon, Item.DisplayName, Item.Id.
 */
using Godot;
using OOPsiversity.Inventory;

namespace OOPsiversity.UI;

public partial class InventorySlotView : Control
{
    public const float SlotSize = 16f;

    private Item _item;
    private bool _selected;
    private int _number;
    private readonly TextureRect _icon;

    public InventorySlotView()
    {
        CustomMinimumSize = new Vector2(SlotSize, SlotSize);
        MouseFilter = MouseFilterEnum.Ignore;

        // Own node so only the icon is Linear (halves 32x32 art cleanly, see PickupMarker); the digits stay crisp.
        _icon = new TextureRect
        {
            Size = CustomMinimumSize,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = TextureFilterEnum.Linear,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(_icon);
    }

    public void Display(Item item, bool selected, int number)
    {
        _item = item;
        _selected = selected;
        _number = number;
        _icon.Texture = item?.Icon;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var box = new Rect2(Vector2.Zero, new Vector2(SlotSize, SlotSize));
        DrawRect(box, new Color(0.1f, 0.08f, 0.14f, 0.8f));
        DrawRect(box.Grow(-0.5f), _selected ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 1f, 1f, 0.45f), false, 1f);

        Font font = GetThemeDefaultFont();
        if (_item == null)
        {
            DrawString(font, new Vector2(5, 12), _number.ToString(), HorizontalAlignment.Left, -1, 8, new Color(1, 1, 1, 0.35f));
            return;
        }

        if (_item.Icon != null)
        {
            return; // drawn by the _icon child (32x32 art has its own padding)
        }

        // Placeholder icon: a colored square (color picked from the item id) with the first letter.
        float hue = Mathf.PosMod(_item.Id.GetHashCode() / 997f, 1f);
        DrawRect(box.Grow(-3f), Color.FromHsv(hue, 0.55f, 0.85f));
        string letter = string.IsNullOrEmpty(_item.DisplayName) ? "?" : _item.DisplayName[..1].ToUpper();
        DrawString(font, new Vector2(5, 12), letter, HorizontalAlignment.Left, -1, 8, Colors.Black);
    }
}
