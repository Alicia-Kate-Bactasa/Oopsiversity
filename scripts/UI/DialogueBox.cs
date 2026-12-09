/*
 * FILE: DialogueBox.cs
 * OWNER: Member 3 (written by Member 1 for the game loop)
 * OOP PILLAR: Encapsulation
 * PURPOSE: Text box for Siomai ni Ki, NPCs, hint papers, the storyline briefing and side events: typewriter lines,
 *          optional choice buttons, and the game pauses while it is open (timer, guards and player all stop).
 *
 * HOW TO USE (from any node):
 *   DialogueBox.Get(this).ShowLines("Siomai ni Ki", new[] { "Line one.", "Line two." });
 *   DialogueBox.Get(this).ShowLines("Siomai ni Ki", lines, new[] { "Ask for advice", "Bye" }, choice => { ... });
 *   DialogueBox.Get(this).ShowConversation(new List<(string, string)> { ("Mochi", "Hi!"), ("Siomai ni Ki", "Hello!") });
 *   The box is created in the current scene the first time and reused; it is freed with the scene.
 *
 * TODO CHECKLIST:
 * - [x] ShowLines(speaker, lines) with typewriter text; E/Space finishes the line, then advances.
 * - [x] ShowConversation(lines) for several speakers taking turns (player rant + Siomai ni Ki).
 * - [x] Optional choices after the last line (arrow keys + E/Space or mouse) -> ChoiceSelected / callback.
 * - [x] Pause the tree while open (emit Opened/Closed); IsAnyOpen for other scripts.
 * - [ ] Dialogue box art and a talk blip SFX (Member 4).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Used by: FavorNpc.cs (Siomai ni Ki and favors), HintPaper.cs, ProctorEvent.cs, the step 4 briefing.
 * - Scene: scenes/ui/dialogue_box.tscn (%SpeakerLabel, %BodyText, %ChoiceContainer, %ContinueLabel).
 */
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OOPsiversity.Autoload;

namespace OOPsiversity.UI;

public partial class DialogueBox : CanvasLayer
{
    public const string ScenePath = "res://scenes/ui/dialogue_box.tscn";

    [Signal] public delegate void OpenedEventHandler();
    [Signal] public delegate void ClosedEventHandler();
    [Signal] public delegate void ChoiceSelectedEventHandler(int index);

    [Export] public float CharactersPerSecond { get; set; } = 40f;

    private static DialogueBox _current;

    private Label _speakerLabel;
    private RichTextLabel _bodyText;
    private HBoxContainer _choiceContainer;
    private Label _continueLabel;

    private (string Speaker, string Text)[] _lines = Array.Empty<(string, string)>();
    private string[] _choices = Array.Empty<string>();
    private Action<int> _onChoice;
    private Action _onClosed;
    private int _lineIndex;
    private float _shownCharacters;
    private ulong _openedOnFrame;
    private bool _wasPaused;

    public bool IsOpen => Visible;

    /// <summary>True while any dialogue box is on screen (e.g. so other scripts skip their input).</summary>
    public static bool IsAnyOpen => _current != null && IsInstanceValid(_current) && _current.IsOpen;

    /// <summary>Returns the current scene's dialogue box, creating it the first time.</summary>
    public static DialogueBox Get(Node from)
    {
        if (_current != null && IsInstanceValid(_current) && _current.IsInsideTree())
            return _current;

        _current = GD.Load<PackedScene>(ScenePath).Instantiate<DialogueBox>();
        Node parent = from.GetTree().CurrentScene ?? from.GetTree().Root;
        parent.AddChild(_current);
        return _current;
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; // keeps typing and reading input while the game is paused
        _speakerLabel = GetNode<Label>("%SpeakerLabel");
        _bodyText = GetNode<RichTextLabel>("%BodyText");
        _choiceContainer = GetNode<HBoxContainer>("%ChoiceContainer");
        _continueLabel = GetNode<Label>("%ContinueLabel");
        Hide();
    }

    public override void _ExitTree()
    {
        if (IsOpen)
            GetTree().Paused = _wasPaused;
        if (_current == this)
            _current = null;
    }

    /// <summary>Shows lines one at a time. If choices are given they appear under the last line.</summary>
    public void ShowLines(string speaker, string[] lines, string[] choices = null, Action<int> onChoice = null, Action onClosed = null)
    {
        var conversation = (lines ?? Array.Empty<string>()).Select(text => (speaker, text));
        ShowConversation(conversation, choices, onChoice, onClosed);
    }

    /// <summary>Like ShowLines, but every line has its own speaker (e.g. the player and an NPC taking turns).</summary>
    public void ShowConversation(IEnumerable<(string Speaker, string Text)> lines, string[] choices = null, Action<int> onChoice = null, Action onClosed = null)
    {
        _lines = lines?.ToArray() ?? Array.Empty<(string, string)>();
        _choices = choices ?? Array.Empty<string>();
        _onChoice = onChoice;
        _onClosed = onClosed;
        _lineIndex = 0;

        _openedOnFrame = Engine.GetProcessFrames();

        if (!IsOpen)
        {
            _wasPaused = GetTree().Paused;
            GetTree().Paused = true;
            Show();
            EmitSignal(SignalName.Opened);
        }

        if (_lines.Length == 0)
        {
            Close();
            return;
        }
        ShowCurrentLine();
    }

    /// <summary>Adds choice buttons under the last line of the current dialogue.</summary>
    public void ShowChoices(string[] choices)
    {
        _choices = choices ?? Array.Empty<string>();
        if (IsOpen && IsLastLine && IsLineFinished)
            BuildChoices();
    }

    public override void _Process(double delta)
    {
        if (!IsOpen || IsLineFinished)
            return;

        int before = (int)_shownCharacters;
        _shownCharacters += CharactersPerSecond * (float)delta;
        if ((int)_shownCharacters / 3 != before / 3)
            SoundManager.Play(SoundManager.Sfx.DialogueBlip, 0f, 0.08f); // typewriter blip
        _bodyText.VisibleCharacters = (int)_shownCharacters;
        if (IsLineFinished)
            OnLineFinished();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsOpen || Engine.GetProcessFrames() == _openedOnFrame)
            return;
        if (!@event.IsActionPressed("interact") && !@event.IsActionPressed("ui_accept"))
            return;

        SoundManager.Play(SoundManager.Sfx.Select);
        GetViewport().SetInputAsHandled();

        if (!IsLineFinished)
        {
            _bodyText.VisibleCharacters = -1;
            _shownCharacters = TotalCharacters;
            OnLineFinished();
            return;
        }

        if (HasChoices)
        {
            // E picks the focused choice (Space/Enter on a focused button already does this through the GUI).
            for (int i = 0; i < _choiceContainer.GetChildCount(); i++)
            {
                if (_choiceContainer.GetChild(i) is Button button && button.HasFocus())
                {
                    PickChoice(i);
                    return;
                }
            }
            return;
        }

        _lineIndex++;
        if (_lineIndex < _lines.Length)
            ShowCurrentLine();
        else
            Close();
    }

    private bool IsLastLine => _lineIndex >= _lines.Length - 1;
    private bool HasChoices => _choices.Length > 0 && IsLastLine;
    private int TotalCharacters => _bodyText.GetTotalCharacterCount();
    private bool IsLineFinished => _bodyText.VisibleCharacters < 0 || _shownCharacters >= TotalCharacters;

    private void ShowCurrentLine()
    {
        ClearChoices();
        _continueLabel.Visible = false;
        var (speaker, text) = _lines[_lineIndex];
        _speakerLabel.Text = speaker ?? "";
        _speakerLabel.Visible = !string.IsNullOrEmpty(speaker);
        _bodyText.Text = text;
        _shownCharacters = 0f;
        _bodyText.VisibleCharacters = 0;
    }

    private void OnLineFinished()
    {
        if (HasChoices)
            BuildChoices();
        else
            _continueLabel.Visible = true;
    }

    private void BuildChoices()
    {
        ClearChoices();
        _continueLabel.Visible = false;
        for (int i = 0; i < _choices.Length; i++)
        {
            int index = i;
            var button = new Button { Text = _choices[i], FocusMode = Control.FocusModeEnum.All };
            button.Pressed += () => PickChoice(index);
            _choiceContainer.AddChild(button);
        }
        if (_choiceContainer.GetChildCount() > 0)
            _choiceContainer.GetChild<Button>(0).CallDeferred(Control.MethodName.GrabFocus);
    }

    private void ClearChoices()
    {
        foreach (var child in _choiceContainer.GetChildren())
            child.QueueFree();
    }

    private void PickChoice(int index)
    {
        var onChoice = _onChoice;
        _onChoice = null;
        Close();
        EmitSignal(SignalName.ChoiceSelected, index);
        onChoice?.Invoke(index); // may open a new dialogue (follow-up answer) or change scenes
    }

    private void Close()
    {
        if (!IsOpen)
            return;

        ClearChoices();
        Hide();
        GetTree().Paused = _wasPaused;

        var onClosed = _onClosed;
        _onClosed = null;
        EmitSignal(SignalName.Closed);
        onClosed?.Invoke();
    }
}
