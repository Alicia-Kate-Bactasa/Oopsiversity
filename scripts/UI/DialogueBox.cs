/*
 * FILE: DialogueBox.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: Text box for Siomai ni Ki prompts, hint papers, and side-favor popups, with optional choice buttons.
 *
 * TODO CHECKLIST:
 * - [ ] Implement ShowLines(speaker, lines) with typewriter text and advance on interact.
 * - [ ] Implement optional choices and emit ChoiceSelected.
 * - [ ] Pause player input while open (emit Opened/Closed).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: FavorNpc.cs, HintPaper.cs, ProctorEvent.cs, Player.cs (input lock), scenes/ui/dialogue_box.tscn.
 */
using Godot;

namespace OOPsiversity.UI;

public partial class DialogueBox : CanvasLayer
{
    // TODO: [Member 3] Player listens to lock movement while the box is open.
    [Signal] public delegate void OpenedEventHandler();
    [Signal] public delegate void ClosedEventHandler();
    [Signal] public delegate void ChoiceSelectedEventHandler(int index);

    [Export] public float CharactersPerSecond { get; set; } = 40f;

    private string[] _lines = System.Array.Empty<string>();
    private int _lineIndex;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        Hide();
    }

    public void ShowLines(string speaker, string[] lines)
    {
        // TODO: [Member 3] Set %SpeakerLabel, store lines, show first line, Show(), emit Opened.
    }

    public void ShowChoices(string[] choices)
    {
        // TODO: [Member 3] Build buttons under %ChoiceContainer.
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // TODO: [Member 3] On "interact": finish typing or advance; Hide() + emit Closed at the end.
    }
}
