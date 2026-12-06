/*
 * FILE: SaveManager.cs
 * OWNER: Member 3 (implemented by Member 1 for the game loop)
 * OOP PILLAR: Encapsulation
 * PURPOSE: Autoload that stores and loads local high scores per difficulty and timer using ConfigFile at user://highscores.cfg.
 *
 * TODO CHECKLIST:
 * - [x] Load() in _Ready() (a missing file on first launch is fine) and Save() after each new best.
 * - [x] TrySubmitScore(): lower grade is better, only overwrite if improved.
 * - [x] GetBestGrade() / HasBest() for ReportCard (and a future title-screen Report Card button).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager.CompleteRun (submit), ReportCard.cs (read), TitleScreen.cs (view high scores later).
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
        Load();
    }

    public void Load()
    {
        Error error = _config.Load(SavePath);
        if (error != Error.Ok && error != Error.FileNotFound)
            GD.PushWarning($"SaveManager: could not load {SavePath} ({error}).");
    }

    public void Save()
    {
        Error error = _config.Save(SavePath);
        if (error != Error.Ok)
            GD.PushWarning($"SaveManager: could not save {SavePath} ({error}).");
    }

    /// <summary>Returns true if this grade is a new best for the difficulty + timer combo.</summary>
    public bool TrySubmitScore(Difficulty difficulty, RunTimer timer, float grade)
    {
        if (grade >= GameManager.FailingGrade)
            return false;
        if (HasBest(difficulty, timer) && grade >= GetBestGrade(difficulty, timer))
            return false;

        _config.SetValue(Section, MakeKey(difficulty, timer), grade);
        Save();
        return true;
    }

    public bool HasBest(Difficulty difficulty, RunTimer timer) => _config.HasSectionKey(Section, MakeKey(difficulty, timer));

    public float GetBestGrade(Difficulty difficulty, RunTimer timer)
    {
        return (float)_config.GetValue(Section, MakeKey(difficulty, timer), GameManager.FailingGrade);
    }

    private static string MakeKey(Difficulty difficulty, RunTimer timer) => $"{difficulty}_{timer}";
}
