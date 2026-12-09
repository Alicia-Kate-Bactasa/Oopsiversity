/*
 * FILE: TurnstileGate.cs
 * OWNER: Member 1 (gates milestone)
 * OOP PILLAR: Encapsulation / Polymorphism (asks the active IViolation whether the player has a card to tap)
 * PURPOSE: The 4-lane ID turnstile at Portal 1 and Portal 2 (idle-gate.png). It blocks the gap in the wall. Pressing E taps
 *          the player's ID: the lane nearest to the player opens (first/second/third/fourth-gate-open.PNG), stays open
 *          while the player walks through, then closes. Without an ID (IdViolation.CanTapGate) it refuses.
 *
 * HOW IT IS BUILT:
 *   - Root Area2D (layer 5 interactables) = where the player can tap, on either side of the gate.
 *   - Sprite2D shows idle-gate.png, or a lane's 8x3 sheet of 128x24 frames while that lane animates (20 frames:
 *     opening, fully open around frame 9, closing). Scale the Sprite2D to resize the gate; the barrier follows it.
 *   - Barrier (StaticBody2D, layer 1 world): pieces built in _Ready from the pixel layout below. The booths are always
 *     solid; each lane's flap is a separate piece that turns off while that lane is open. Guards ignore the barrier.
 *
 * TODO CHECKLIST:
 * - [x] Blocks the player (world layer) except through an open lane; guards walk through (collision exceptions).
 * - [x] E taps the ID: nearest lane plays its open animation, flap collision off, then closes once the player is through.
 * - [x] No ID (IViolation.CanTapGate false): "No ID to tap" line, the gate stays shut.
 * - [ ] A beep / gate sound when the team has audio.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: IInteractable, Player, ViolationManager.ActiveViolation (CanTapGate), DialogueBox, group "guards".
 * - Used by: outside_street.tscn YSort/Props/Portal1Turnstile and Portal2Turnstile (turnstile_gate.tscn instances).
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;
using OOPsiversity.UI;

namespace OOPsiversity.World;

public partial class TurnstileGate : Area2D, IInteractable
{
    [Export] public Texture2D IdleTexture { get; set; }
    [Export] public Texture2D Lane1Texture { get; set; }
    [Export] public Texture2D Lane2Texture { get; set; }
    [Export] public Texture2D Lane3Texture { get; set; }
    [Export] public Texture2D Lane4Texture { get; set; }

    [Export] public float FramesPerSecond { get; set; } = 24f;

    /// <summary>An open lane closes after this long if nobody walks through it.</summary>
    [Export] public float AutoCloseSeconds { get; set; } = 3f;

    // ── Pixel layout of idle-gate.png (128x24), measured from the art ──
    private const int FrameWidth = 128;
    private const int FrameHeight = 24;
    private const int SheetColumns = 8;
    private const int SheetRows = 3;
    private const int AnimFrames = 20;
    private const int FlapOffFrame = 4;   // the flap is out of the way from here while opening
    private const int OpenFrame = 9;      // fully open (frames 7-11 in the art)
    private const int SolidLeft = 19;     // first and last opaque columns of the gate
    private const int SolidRight = 108;
    private const int BarrierTop = 13;    // rows of the turnstile base the barrier covers
    private const int BarrierBottom = 19;
    private static readonly int[] LaneStart = { 41, 54, 67, 80 }; // flap columns 42-49, 55-62, 68-75, 81-88, plus 1 px each side
    private const int LaneWidth = 10;
    // The player's 12 px foot box is almost as wide as one open lane (about 16 px at this scale), so the booths beside each lane
    // stop this many sprite pixels short of it. That gives a few pixels of slack: you no longer have to line up perfectly.
    private const float LanePad = 1.5f;

    private enum Phase { Closed, Opening, Open, Closing }

    private Sprite2D _sprite;
    private StaticBody2D _barrier;
    private readonly CollisionShape2D[] _flaps = new CollisionShape2D[4];
    private Phase _phase = Phase.Closed;
    private int _lane = -1;
    private int _frame;
    private float _frameTimer;
    private float _openTimer;
    private float _tapSide;
    private Player _player;

    public override void _Ready()
    {
        _sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
        _barrier = GetNodeOrNull<StaticBody2D>("Barrier");
        if (_sprite == null || _barrier == null)
        {
            GD.PushWarning($"{Name}: TurnstileGate needs Sprite2D and Barrier children (use turnstile_gate.tscn).");
            return;
        }

        ShowIdle();
        BuildBarrier();
        CallDeferred(MethodName.LetGuardsThrough);
    }

    // ── IInteractable ──
    public string GetPrompt() => "E: Tap ID";

    public bool CanInteract(Player player) => player != null && _phase == Phase.Closed && _sprite != null;

    public void Interact(Player player)
    {
        if (!CanInteract(player))
            return;

        var violation = GetNode<ViolationManager>("/root/ViolationManager").ActiveViolation;
        if (violation != null && !violation.CanTapGate)
        {
            SoundManager.Play(SoundManager.Sfx.Denied);
            string who = GetNode<GameManager>("/root/GameManager").SelectedCharacter.ToString();
            DialogueBox.Get(this).ShowLines(who, new[] { "*taps empty pocket* ...Right. No ID, no entry. Maybe someone outside can help." });
            return;
        }

        SoundManager.Play(SoundManager.Sfx.Beep); // ID tap accepted
        _player = player;
        _lane = NearestLane(ToLocal(player.GlobalPosition).X);
        _tapSide = Mathf.Sign(ToLocal(player.GlobalPosition).Y - BarrierCenterY);
        _phase = Phase.Opening;
        _frame = 0;
        _frameTimer = 0f;

        Texture2D sheet = LaneTexture(_lane);
        if (sheet == null)
        {
            // No art for this lane: just open it without animating.
            SetFlap(_lane, false);
            _phase = Phase.Open;
            _openTimer = 0f;
            return;
        }
        _sprite.Texture = sheet;
        _sprite.Hframes = SheetColumns;
        _sprite.Vframes = SheetRows;
        _sprite.Frame = 0;
    }

    public override void _Process(double delta)
    {
        switch (_phase)
        {
            case Phase.Opening:
                if (Advance((float)delta))
                {
                    if (_frame >= FlapOffFrame)
                        SetFlap(_lane, false);
                    if (_frame >= OpenFrame)
                    {
                        _phase = Phase.Open;
                        _openTimer = 0f;
                    }
                }
                break;

            case Phase.Open:
                _openTimer += (float)delta;
                if (!IsPlayerInLane() && (HasPlayerCrossed() || _openTimer >= AutoCloseSeconds))
                {
                    _phase = Phase.Closing;
                    SetFlap(_lane, true);
                    if (LaneTexture(_lane) == null)
                        FinishClosing();
                }
                break;

            case Phase.Closing:
                if (Advance((float)delta) && _frame >= AnimFrames - 1)
                    FinishClosing();
                break;
        }
    }

    /// <summary>Steps the lane animation at FramesPerSecond. Returns true when the frame changed.</summary>
    private bool Advance(float delta)
    {
        _frameTimer += delta;
        float step = 1f / Mathf.Max(FramesPerSecond, 1f);
        if (_frameTimer < step)
            return false;

        _frameTimer -= step;
        _frame = Mathf.Min(_frame + 1, AnimFrames - 1);
        _sprite.Frame = _frame;
        return true;
    }

    private void FinishClosing()
    {
        _phase = Phase.Closed;
        _lane = -1;
        _player = null;
        ShowIdle();
    }

    private void ShowIdle()
    {
        _sprite.Frame = 0; // reset before shrinking the grid so the frame is never out of range
        _sprite.Hframes = 1;
        _sprite.Vframes = 1;
        if (IdleTexture != null)
            _sprite.Texture = IdleTexture;
    }

    // ── Barrier ──
    private void BuildBarrier()
    {
        // Booths between the lanes are always solid, but pulled back a little from each lane (LanePad) so an open lane is easy to walk into.
        float from = SolidLeft;
        for (int lane = 0; lane < LaneStart.Length; lane++)
        {
            AddPiece(from, LaneStart[lane] - LanePad);
            from = LaneStart[lane] + LaneWidth + LanePad;
        }
        AddPiece(from, SolidRight);

        // One flap per lane, switched off while that lane is open.
        for (int lane = 0; lane < LaneStart.Length; lane++)
            _flaps[lane] = AddPiece(LaneStart[lane], LaneStart[lane] + LaneWidth);
    }

    private CollisionShape2D AddPiece(float fromColumn, float toColumn)
    {
        if (toColumn <= fromColumn)
            return null;

        float left = SpriteToLocalX(fromColumn);
        float right = SpriteToLocalX(toColumn);
        float top = SpriteToLocalY(BarrierTop);
        float bottom = SpriteToLocalY(BarrierBottom);

        var piece = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(Mathf.Abs(right - left), Mathf.Abs(bottom - top)) },
            Position = new Vector2((left + right) / 2f, (top + bottom) / 2f),
        };
        _barrier.AddChild(piece);
        return piece;
    }

    private void SetFlap(int lane, bool solid)
    {
        if (lane >= 0 && lane < _flaps.Length && _flaps[lane] != null)
            _flaps[lane].SetDeferred(CollisionShape2D.PropertyName.Disabled, !solid);
    }

    /// <summary>Guards (staff) walk through the gate; only the player is stopped.</summary>
    private void LetGuardsThrough()
    {
        foreach (Node node in GetTree().GetNodesInGroup("guards"))
            if (node is PhysicsBody2D guard)
                guard.AddCollisionExceptionWith(_barrier);
    }

    // ── Lanes ──
    private int NearestLane(float localX)
    {
        int best = 0;
        float bestDistance = float.MaxValue;
        for (int lane = 0; lane < LaneStart.Length; lane++)
        {
            float distance = Mathf.Abs(localX - LaneCenterX(lane));
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = lane;
            }
        }
        return best;
    }

    private bool IsPlayerInLane()
    {
        if (!IsInstanceValid(_player) || _lane < 0)
            return false;

        Vector2 local = ToLocal(_player.GlobalPosition);
        float halfWidth = Mathf.Abs(SpriteToLocalX(LaneStart[_lane] + LaneWidth) - SpriteToLocalX(LaneStart[_lane])) / 2f + 4f;
        return Mathf.Abs(local.X - LaneCenterX(_lane)) <= halfWidth
            && local.Y >= SpriteToLocalY(BarrierTop) - 8f
            && local.Y <= SpriteToLocalY(BarrierBottom) + 8f;
    }

    /// <summary>The player is now on the other side of the barrier from where they tapped.</summary>
    private bool HasPlayerCrossed()
    {
        if (!IsInstanceValid(_player))
            return true;
        float side = Mathf.Sign(ToLocal(_player.GlobalPosition).Y - BarrierCenterY);
        return side != 0f && side != _tapSide;
    }

    private Texture2D LaneTexture(int lane) => lane switch
    {
        0 => Lane1Texture,
        1 => Lane2Texture,
        2 => Lane3Texture,
        3 => Lane4Texture,
        _ => null,
    };

    private float LaneCenterX(int lane) => SpriteToLocalX(LaneStart[lane] + LaneWidth / 2f);

    private float BarrierCenterY => (SpriteToLocalY(BarrierTop) + SpriteToLocalY(BarrierBottom)) / 2f;

    // Sprite pixel -> this node's local space (the Sprite2D is centered, scaled and maybe offset).
    private float SpriteToLocalX(float column) => _sprite.Position.X + (column - FrameWidth / 2f) * _sprite.Scale.X;
    private float SpriteToLocalY(float row) => _sprite.Position.Y + (row - FrameHeight / 2f) * _sprite.Scale.Y;
}
