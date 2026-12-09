/*
 * FILE: SoundManager.cs
 * OWNER: Member 1 (sound pass)
 * OOP PILLAR: Encapsulation (one place owns every sound player; the rest of the game calls Play/PlayAt by name)
 * PURPOSE: Autoload that plays the chiptune sound effects in assets/audio/sfx/. Keeps a small pool of voices so sounds can
 *          overlap, gives every Button in the game a click and a focus tick automatically, and plays world sounds
 *          (landing items) from a position so far-away ones are quieter. Runs while paused so menus still click.
 *
 * TODO CHECKLIST:
 * - [x] Play(name, volumeDb, pitchJitter) with a voice pool and cached streams.
 * - [x] PlayAt(name, position) for world sounds (AudioStreamPlayer2D, fades with distance).
 * - [x] Every BaseButton: "ui_click" on press; focus changes made by the player: "ui_move".
 * - [ ] Background music (assets/audio/bgm/) when there is a track.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Registered in project.godot as the "SoundManager" autoload. Volume comes from the Master bus (GameSettings / Options).
 * - Sound files: assets/audio/sfx/<name>.wav (generated, see the list in SoundManager.Sfx).
 */
using System.Collections.Generic;
using Godot;

namespace OOPsiversity.Autoload;

public partial class SoundManager : Node
{
    /// <summary>Sound names, matching assets/audio/sfx/&lt;name&gt;.wav.</summary>
    public static class Sfx
    {
        public const string UiMove = "ui_move", UiClick = "ui_click", Pause = "pause", DialogueBlip = "dialogue_blip", Denied = "denied", Select = "select";
        public const string StepWalk = "step_walk", StepRun = "step_run";
        public const string Pickup = "pickup", PickupBonus = "pickup_bonus", Equip = "equip", Search = "search", BackpackFound = "backpack_found";
        public const string Throw = "throw", LandSoft = "land_soft";
        public const string Door = "door", Stairs = "stairs", Beep = "beep", TaskDone = "task_done", Checkpoint = "checkpoint", TimerTick = "timer_tick";
        public const string GuardSuspicious = "guard_suspicious", GuardAlert = "guard_alert", Caught = "caught", Escape = "escape";
        public const string AbilityEnd = "ability_end", AbilityReady = "ability_ready";
        public const string RouletteTick = "roulette_tick", RouletteLand = "roulette_land", Paper = "paper";
    }

    private const string SfxFolder = "res://assets/audio/sfx/";
    private const int Voices = 12;
    private const float BaseVolumeDb = -4f;
    private const ulong UserFocusWindowMs = 250; // a focus change this soon after input was made by the player

    private static SoundManager _instance;

    private readonly List<AudioStreamPlayer> _players = new();
    private readonly Dictionary<string, AudioStream> _streams = new();
    private int _next;
    private ulong _lastInputMs;
    private ulong _lastClickMs;

    public override void _Ready()
    {
        _instance = this;
        ProcessMode = ProcessModeEnum.Always;
        for (int i = 0; i < Voices; i++)
        {
            var player = new AudioStreamPlayer();
            AddChild(player);
            _players.Add(player);
        }

        GetTree().NodeAdded += OnNodeAdded;
        GetViewport().GuiFocusChanged += OnFocusChanged;
    }

    public override void _ExitTree()
    {
        if (_instance == this)
            _instance = null;
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey or InputEventMouseMotion or InputEventJoypadButton or InputEventJoypadMotion)
            _lastInputMs = Time.GetTicksMsec();
    }

    /// <summary>Plays a sound everyone hears the same (UI, the player's own actions, alarms).</summary>
    public static void Play(string name, float volumeDb = 0f, float pitchJitter = 0f, float pitch = 1f)
    {
        if (_instance == null || _instance.Load(name) is not { } stream)
            return;

        AudioStreamPlayer player = _instance.NextVoice();
        player.Stream = stream;
        player.VolumeDb = BaseVolumeDb + volumeDb;
        player.PitchScale = pitch * (pitchJitter > 0f ? 1f + (float)GD.RandRange(-pitchJitter, pitchJitter) : 1f);
        player.Play();
    }

    /// <summary>Plays a sound at a place in the map: quieter the further it is from the camera.</summary>
    public static void PlayAt(string name, Node2D near, Vector2 position, float volumeDb = 0f)
    {
        if (_instance == null || near == null || !near.IsInsideTree() || _instance.Load(name) is not { } stream)
            return;

        var player = new AudioStreamPlayer2D
        {
            Stream = stream,
            VolumeDb = BaseVolumeDb + volumeDb,
            MaxDistance = 360f,
            Attenuation = 1.5f,
        };
        Node parent = near.GetTree().CurrentScene ?? near;
        parent.AddChild(player);
        player.GlobalPosition = position;
        player.Finished += player.QueueFree;
        player.Play();
    }

    private AudioStream Load(string name)
    {
        if (_streams.TryGetValue(name, out var cached))
            return cached;

        string path = $"{SfxFolder}{name}.wav";
        AudioStream stream = ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;
        if (stream == null)
            GD.PushWarning($"SoundManager: no sound file {path}");
        _streams[name] = stream;
        return stream;
    }

    /// <summary>Round-robin over the pool, preferring a voice that is free.</summary>
    private AudioStreamPlayer NextVoice()
    {
        for (int i = 0; i < _players.Count; i++)
        {
            var player = _players[(_next + i) % _players.Count];
            if (!player.Playing)
            {
                _next = (_next + i + 1) % _players.Count;
                return player;
            }
        }
        var oldest = _players[_next];
        _next = (_next + 1) % _players.Count;
        return oldest;
    }

    private void OnNodeAdded(Node node)
    {
        if (node is BaseButton button)
            button.Pressed += OnButtonPressed;
    }

    private void OnButtonPressed()
    {
        _lastClickMs = Time.GetTicksMsec();
        Play(Sfx.UiClick);
    }

    private void OnFocusChanged(Control control)
    {
        ulong now = Time.GetTicksMsec();
        // Only when the player moved the focus (not a screen focusing its first button), and not right after a click.
        if (now - _lastInputMs > UserFocusWindowMs || now - _lastClickMs < UserFocusWindowMs)
            return;
        Play(Sfx.UiMove, -2f);
    }
}
