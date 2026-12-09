/*
 * FILE: InventorySlotView.cs
 * OWNER: Member 1 (inventory milestone)
 * OOP PILLAR: Supporting
 * PURPOSE: One 18x18 pixel inventory box on the HUD: the item's Icon if it has one, otherwise a colored square with the item's
 *          first letter. The selected slot has a gold frame and pops up (a little bounce when it becomes selected); the key number sits in the corner.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Created by: HudController (InventorySlots bar). Reads: Item.Icon, Item.DisplayName, Item.Id. Boxes: assets/ui/px/hud_slot*.png.
 */
using Godot;
using OOPsiversity.Inventory;

namespace OOPsiversity.UI;

public partial class InventorySlotView : Control
{
    public const float SlotSize = 18f;
    public const float Lift = 3f; // how far the selected slot rises

    private Item _item;
    private bool _selected;
    private int _number;
    private float _lift;
    private Tween _liftTween;
    private readonly TextureRect _icon;
    private readonly StyleBox _normalStyle = UiKit.Pixel("hud_slot", new Color(0.11f, 0.08f, 0.19f, 0.9f), new Color(0.54f, 0.5f, 0.66f));
    private readonly StyleBox _selectedStyle = UiKit.Pixel("hud_slot_sel", new Color(0.18f, 0.14f, 0.27f, 0.95f), new Color(1f, 0.85f, 0.3f));

    public InventorySlotView()
    {
        CustomMinimumSize = new Vector2(SlotSize, SlotSize + Lift);
        MouseFilter = MouseFilterEnum.Ignore;

        // Own node so only the icon is Linear (halves 32x32 art cleanly, see PickupMarker); the digits stay crisp.
        _icon = new TextureRect
        {
            Size = new Vector2(SlotSize - 2, SlotSize - 2),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = TextureFilterEnum.Linear,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(_icon);
        SetLift(0f);
    }

    public void Display(Item item, bool selected, int number)
    {
        bool becameSelected = selected && !_selected;
        _item = item;
        _selected = selected;
        _number = number;
        _icon.Texture = item?.Icon;

        _liftTween?.Kill();
        if (becameSelected)
        {
            _liftTween = CreateTween();
            _liftTween.TweenMethod(Callable.From<float>(SetLift), 0f, Lift, 0.18f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }
        else
        {
            SetLift(selected ? Lift : 0f);
        }
        QueueRedraw();
    }

    private void SetLift(float value)
    {
        _lift = value;
        _icon.Position = new Vector2(1, Lift - _lift + 1);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var box = new Rect2(0, Lift - _lift, SlotSize, SlotSize);
        (_selected ? _selectedStyle : _normalStyle).Draw(GetCanvasItem(), box);

        Font font = GetThemeDefaultFont();
        if (_item == null)
        {
            DrawString(font, new Vector2(box.Position.X + 7, box.End.Y - 3), _number.ToString(), HorizontalAlignment.Left, -1, 8, new Color(1, 1, 1, 0.3f));
            return;
        }

        if (_item.Icon == null)
        {
            // Placeholder icon: a colored square (color picked from the item id) with the first letter.
            float hue = Mathf.PosMod(_item.Id.GetHashCode() / 997f, 1f);
            DrawRect(box.Grow(-3f), Color.FromHsv(hue, 0.55f, 0.85f));
            string letter = string.IsNullOrEmpty(_item.DisplayName) ? "?" : _item.DisplayName[..1].ToUpper();
            DrawString(font, new Vector2(box.Position.X + 6, box.End.Y - 3), letter, HorizontalAlignment.Left, -1, 8, Colors.Black);
        }

        // Key number in the corner, over the icon.
        DrawStringOutline(font, new Vector2(box.End.X - 6, box.End.Y - 1), _number.ToString(), HorizontalAlignment.Left, -1, 8, 2, Colors.Black);
        DrawString(font, new Vector2(box.End.X - 6, box.End.Y - 1), _number.ToString(), HorizontalAlignment.Left, -1, 8, new Color(1, 1, 1, 0.9f));
    }
}
