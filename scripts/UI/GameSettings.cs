/*
 * FILE: GameSettings.cs
 * OWNER: Member 1 (landing page)
 * OOP PILLAR: Encapsulation
 * PURPOSE: Player settings from the Options menu (fullscreen, V-Sync, master volume). Saved to user://settings.cfg and
 *          applied once at startup (TitleScreen calls EnsureLoaded). Other code reads the values; only the Set... methods change them.
 *
 * TODO CHECKLIST:
 * - [x] Fullscreen, V-Sync and master volume (0-10 on the Master bus), saved after every change.
 * - [ ] Music / SFX volume once the team adds those audio buses.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: DisplayServer (window mode, V-Sync), AudioServer (Master bus).
 * - Used by: OptionsMenu (Settings tab), TitleScreen (EnsureLoaded on startup).
 */
using Godot;

namespace OOPsiversity.UI;

public static class GameSettings
{
    private const string FilePath = "user://settings.cfg";
    private const string Section = "settings";
    public const int MaxVolume = 10;

    private static bool _loaded;

    public static bool Fullscreen { get; private set; }
    public static bool VSync { get; private set; } = true;

    /// <summary>Master volume in steps of 10%: 0 (muted) to MaxVolume.</summary>
    public static int MasterVolume { get; private set; } = 8;

    /// <summary>Reads settings.cfg the first time and applies it. Safe to call from every screen.</summary>
    public static void EnsureLoaded()
    {
        if (_loaded)
            return;
        _loaded = true;

        Fullscreen = IsWindowFullscreen();
        var config = new ConfigFile();
        if (config.Load(FilePath) == Error.Ok)
        {
            Fullscreen = (bool)config.GetValue(Section, "fullscreen", Fullscreen);
            VSync = (bool)config.GetValue(Section, "vsync", VSync);
            MasterVolume = Mathf.Clamp((int)config.GetValue(Section, "master_volume", MasterVolume), 0, MaxVolume);
        }
        Apply();
    }

    public static void SetFullscreen(bool on)
    {
        Fullscreen = on;
        ApplyAndSave();
    }

    public static void SetVSync(bool on)
    {
        VSync = on;
        ApplyAndSave();
    }

    public static void SetMasterVolume(int steps)
    {
        MasterVolume = Mathf.Clamp(steps, 0, MaxVolume);
        ApplyAndSave();
    }

    private static void ApplyAndSave()
    {
        Apply();
        var config = new ConfigFile();
        config.SetValue(Section, "fullscreen", Fullscreen);
        config.SetValue(Section, "vsync", VSync);
        config.SetValue(Section, "master_volume", MasterVolume);
        config.Save(FilePath);
    }

    private static void Apply()
    {
        if (Fullscreen != IsWindowFullscreen())
            DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);

        DisplayServer.WindowSetVsyncMode(VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);

        AudioServer.SetBusMute(0, MasterVolume == 0);
        AudioServer.SetBusVolumeDb(0, MasterVolume == 0 ? -80f : Mathf.LinearToDb(MasterVolume / (float)MaxVolume));
    }

    private static bool IsWindowFullscreen()
    {
        var mode = DisplayServer.WindowGetMode();
        return mode == DisplayServer.WindowMode.Fullscreen || mode == DisplayServer.WindowMode.ExclusiveFullscreen;
    }
}
