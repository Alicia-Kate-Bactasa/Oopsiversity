/*
 * FILE: SaveManager.cs
 * OWNER: Member 3
 * OOP PILLAR: Encapsulation
 * PURPOSE: Autoload that stores and loads local high scores per difficulty and timer using ConfigFile at user://highscores.cfg.
 *
 * TODO CHECKLIST:
 * - [ ] Implement Load() in _Ready() and Save() after each finished run.
 * - [ ] Implement TrySubmitScore(): lower grade is better, only overwrite if improved.
 * - [ ] Expose GetBestGrade() for ReportCard and TitleScreen's Report Card button.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ReportCard.cs (submit/read), TitleScreen.cs (view high scores), GameManager (final grade).
 */
using Godot;
using OOPsiversity.Core;

namespace OOPsiversity.Autoload;

/// <summary>Autoload name: SaveManager (see project.godot).</summary>
public partial class SaveManager : Node
{
    private const string SavePath = "user://highscores.cfg";
    private const string Section = "high_scores";

    private readonly ConfigFile _config = new();

    public override void _Ready()
    {
        // TODO: [Member 3] Call Load(); ignore Error.FileNotFound on first launch.
    }

    public void Load()
    {
        // TODO: [Member 3] _config.Load(SavePath)
    }

    public void Save()
    {
        // TODO: [Member 3] _config.Save(SavePath)
    }

    /// <summary>Returns true if this grade is a new best for the difficulty + timer combo.</summary>
    public bool TrySubmitScore(Difficulty difficulty, RunTimer timer, float grade)
    {
        // TODO: [Member 3] Compare with GetBestGrade(); lower is better; save if improved.
        return false;
    }

    public float GetBestGrade(Difficulty difficulty, RunTimer timer)
    {
        // TODO: [Member 3] return (float)_config.GetValue(Section, MakeKey(difficulty, timer), 5.0f);
        return 5.0f;
    }

    private static string MakeKey(Difficulty difficulty, RunTimer timer) => $"{difficulty}_{timer}";
}
