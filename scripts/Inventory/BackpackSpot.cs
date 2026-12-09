/*
 * FILE: BackpackSpot.cs
 * OWNER: Member 1 (inventory milestone)
 * OOP PILLAR: Encapsulation
 * PURPOSE: A hiding spot (locker, bush, trash bin...) the player can search with E. Every run, GameManager picks
 *          2 random spots across all maps to hold a backpack; searching one unlocks 3 extra inventory slots.
 *
 * HOW TO ADD ONE (Godot editor):
 *   Open a map, select Interactables/BackpackSpots, click "Instantiate Child Scene" (chain icon), pick
 *   scenes/interactables/backpack_spot.tscn, drag it onto the locker/bush, and set SpotName in the Inspector.
 *   No code changes: GameManager finds every placed spot automatically.
 *   Tick CanHoldCure on lockers/cabinets that may hide the violation's cure (some runs only, GameManager.CureStashChance).
 *
 * TODO CHECKLIST:
 * - [x] Prompt "E: Search <SpotName>"; backpack if this spot was picked this run, otherwise "Nothing here".
 * - [x] Only one backpack per run: once you have it, the other spot is empty.
 * - [x] SpotName falls back to the node name (duplicated spots each read their own name); empty spots say varied lines.
 * - [x] SearchIndicator: sparkle, and a magnifying glass when the player is near, until the spot is searched.
 * - [x] CanHoldCure spots may hide the violation's cure item (black socks, shoes, proper uniform); finding it cures right away.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager (Inventory, PickBackpackSpots, PickCureSpot), ViolationManager (cure), Item.Use, RunInventory (HasBackpackAt, KeyFor), InventorySystem.UnlockBag, DialogueBox.
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;
using OOPsiversity.UI;
using OOPsiversity.World;

namespace OOPsiversity.Inventory;

public partial class BackpackSpot : Area2D, IInteractable
{
    /// <summary>What the player searches, shown in the prompt: "locker", "bush", "trash bin"... Leave empty to use the node's name.</summary>
    [Export] public string SpotName { get; set; } = "";

    /// <summary>Lockers and cabinets: this spot may hide the run's cure item (black socks, school shoes, proper uniform).</summary>
    [Export] public bool CanHoldCure { get; set; }

    private GameManager _gameManager;
    private string _key;
    private bool _searched;

    private static readonly string[] EmptyLines =
    {
        "Nothing in this {0}.",
        "Just old papers in this {0}.",
        "Only dust in this {0}.",
        "Someone's lost pen... no backpack in this {0}.",
    };

    /// <summary>The name used in prompts and dialogue: SpotName, or the node name (digits removed) if SpotName is empty.</summary>
    private string Label => !string.IsNullOrWhiteSpace(SpotName) ? SpotName : Name.ToString().TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', ' ', '_').ToLower();

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>("/root/GameManager");
        _key = RunInventory.KeyFor(this);
        _searched = _key != null && _gameManager.Inventory.IsTaken(_key);
        AreaIndicator.Attach<SearchIndicator>(this, () => !_searched && _gameManager.IsRunActive);
    }

    public string GetPrompt() => _searched ? $"{Capitalize(Label)} (searched)" : $"E: Search {Label}";

    public bool CanInteract(Player player) => !_searched && _gameManager.IsRunActive;

    public void Interact(Player player)
    {
        if (!CanInteract(player))
            return;

        _searched = true;
        if (_key != null)
            _gameManager.Inventory.MarkTaken(_key);

        string who = _gameManager.SelectedCharacter.ToString();
        var inventory = player.Inventory;
        bool hasBackpackHere = _key != null && _gameManager.Inventory.HasBackpackAt(_key);

        SoundManager.Play(SoundManager.Sfx.Search);
        string line;
        if (TryTakeCure(player, out string cureLine))
        {
            line = cureLine;
            SoundManager.Play(SoundManager.Sfx.Equip);
        }
        else if (hasBackpackHere && inventory != null && !inventory.HasBag)
        {
            SoundManager.Play(SoundManager.Sfx.BackpackFound);
            inventory.UnlockBag();
            line = "A backpack! Now I can carry 3 more things.";
        }
        else if (hasBackpackHere)
        {
            line = "Another backpack... I already have one.";
        }
        else
        {
            line = string.Format(EmptyLines[(int)(GD.Randi() % EmptyLines.Length)], Label);
        }
        DialogueBox.Get(this).ShowLines(who, new[] { line });
    }

    /// <summary>If the run stashed the violation's cure here, the player puts it on now (cures the violation).</summary>
    private bool TryTakeCure(Player player, out string line)
    {
        line = null;
        if (_key == null || !_gameManager.Inventory.HasCureAt(_key))
            return false;

        var violations = GetNode<ViolationManager>("/root/ViolationManager");
        string cureId = violations.ActiveViolation?.CureItemId;
        string path = cureId != null ? Violations.Scenario.ItemPath(cureId) : null;
        if (path == null || !ResourceLoader.Exists(path))
            return false;

        var cure = GD.Load<Item>(path);
        if (violations.IsCured)
        {
            line = $"A spare {cure.DisplayName.ToLower()}... I'm already sorted, though.";
            return true;
        }

        cure.Use(player); // cures the violation; the player switches back to the normal look
        line = $"{cure.DisplayName}! Someone left it in this {Label}. Now I look like I belong here.";
        return true;
    }

    private static string Capitalize(string text) => string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0]) + text[1..];
}
