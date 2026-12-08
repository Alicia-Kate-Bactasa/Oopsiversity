/*
 * FILE: ScenarioLibrary.cs
 * OWNER: Member 1 (step 4: roulette + storyline)
 * OOP PILLAR: Polymorphism (each scenario carries its own IViolation)
 * PURPOSE: The 10 storylines from the team's scenario list (4 Easy, 4 Medium, 2 Hard). Edit the text, routes and points here.
 *
 * TODO CHECKLIST:
 * - [x] Easy: socks, slippers, skirt, shoes. Medium: PE shirt, org shirt, bottoms, alterations. Hard: hair color, no ID.
 * - [ ] Step 5: place each task's item / spot in the maps (task ids below).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Scenario.cs, ViolationManager.RollScenario(), UniformViolation / AppearanceViolation / IdViolation.
 */
using System.Collections.Generic;
using System.Linq;
using OOPsiversity.Core;

namespace OOPsiversity.Violations;

public static class ScenarioLibrary
{
    public static IReadOnlyList<Scenario> ForDifficulty(Difficulty difficulty) => All.Where(s => s.Difficulty == difficulty).ToList();

    public static readonly IReadOnlyList<Scenario> All = new List<Scenario>
    {
        // ── Easy ──
        new()
        {
            Difficulty = Difficulty.Easy,
            CreateViolation = () => new UniformViolation(UniformIssue.Socks),
            StartPortal = PortalId.Portal1, ExitPortal = PortalId.Portal2,
            Checkpoints = new[] { Checkpoint.Bunzel2F, Checkpoint.Canteen },
            Tasks = new[]
            {
                ("submit_assignment", "Submit IS3106 assignment", "LB286", 50),
                ("usb_drive", "Collect USB drive", "DCISM Faculty", 20),
                ("buy_coffee", "Buy coffee", "Canteen", 15),
            },
            CureHint = "Find black socks",
            Story = "Read the hint outside to find the guard's blind spot. Sneak into Bunzel to submit your assignment, grab your USB, and hit the canteen before slipping out Portal 2.",
        },
        new()
        {
            Difficulty = Difficulty.Easy,
            CreateViolation = () => new UniformViolation(UniformIssue.Slippers),
            StartPortal = PortalId.Portal2, ExitPortal = PortalId.Portal1,
            Checkpoints = new[] { Checkpoint.Bunzel1F },
            Tasks = new[]
            {
                ("return_book", "Return library book", "Library", 40),
                ("highlighter", "Collect dropped highlighter", "Bunzel 1F", 10),
            },
            CureHint = "Find shoes",
            Story = "Wait for the guard at Portal 2 to check a vehicle, slip inside, return your book at the Bunzel ground floor, and escape through Portal 1.",
        },
        new()
        {
            Difficulty = Difficulty.Easy,
            CreateViolation = () => new UniformViolation(UniformIssue.Skirt),
            StartPortal = PortalId.Portal1, ExitPortal = PortalId.Portal1,
            Checkpoints = new[] { Checkpoint.Canteen },
            Tasks = new[]
            {
                ("buy_scantron", "Buy exam scantron", "Canteen", 30),
                ("dropped_pen", "Collect dropped pen", "Canteen", 10),
            },
            Story = "You only need a scantron. Sneak behind the Canteen kiosks, buy the sheet, grab a stray pen for extra points, and re-exit Portal 1 before the roving guard loops back.",
        },
        new()
        {
            Difficulty = Difficulty.Easy,
            CreateViolation = () => new UniformViolation(UniformIssue.Shoes),
            StartPortal = PortalId.Portal2, ExitPortal = PortalId.Portal2,
            Checkpoints = new[] { Checkpoint.Bunzel1F },
            Tasks = new[]
            {
                ("sign_attendance", "Sign attendance sheet", "Bunzel 1F Lobby", 50),
            },
            Story = "You are late and wearing bright sneakers. Trigger a distraction outside Portal 2, sprint to the Bunzel lobby to sign the attendance sheet, and immediately run back out.",
        },

        // ── Medium ──
        new()
        {
            Difficulty = Difficulty.Medium,
            CreateViolation = () => new UniformViolation(UniformIssue.PeShirt),
            StartPortal = PortalId.Portal1, ExitPortal = PortalId.Portal2,
            Checkpoints = new[] { Checkpoint.Canteen, Checkpoint.Bunzel2F },
            Tasks = new[]
            {
                ("project_code", "Meet groupmate for project code", "Bunzel 2F", 60),
                ("laptop_charger", "Collect laptop charger", "Canteen", 30),
                ("notebook", "Collect notebook", "Bunzel", 20),
            },
            Story = "Infiltrate through Portal 1. Navigate the Canteen tables to grab your charger, head up to Bunzel to get the code from your groupmate, and stealthily extract through Portal 2.",
        },
        new()
        {
            Difficulty = Difficulty.Medium,
            CreateViolation = () => new UniformViolation(UniformIssue.OrgShirt),
            StartPortal = PortalId.Portal2, ExitPortal = PortalId.Portal2,
            Checkpoints = new[] { Checkpoint.Bunzel1F },
            Tasks = new[]
            {
                ("org_fee", "Pay org fee at booth", "Org Booth", 50),
                ("syllabus", "Collect printed syllabus", "Bunzel 1F", 20),
            },
            Story = "Sneak in to handle org business. Dodge the lobby guards, pay your fee, snag the syllabus off a table, and escape out the front gate.",
        },
        new()
        {
            Difficulty = Difficulty.Medium,
            CreateViolation = () => new UniformViolation(UniformIssue.Bottoms),
            StartPortal = PortalId.Portal1, ExitPortal = PortalId.Portal1,
            Checkpoints = new[] { Checkpoint.Canteen },
            Tasks = new[]
            {
                ("umbrella", "Grab forgotten umbrella", "Canteen", 30),
                ("water_bottle", "Collect water bottle", "Canteen", 15),
            },
            Story = "You left your things at the Canteen yesterday. Slip past the strict gate guards, retrieve your umbrella and bottle, and sneak back out without triggering suspicion.",
        },
        new()
        {
            Difficulty = Difficulty.Medium,
            CreateViolation = () => new UniformViolation(UniformIssue.Alterations),
            StartPortal = PortalId.Portal2, ExitPortal = PortalId.Portal2,
            Checkpoints = new[] { Checkpoint.Bunzel1F },
            Tasks = new[]
            {
                ("excuse_letter", "Drop off excuse letter", "Faculty desk", 50),
            },
            Story = "You just need to drop a letter at the faculty desk. Sneak inside, carefully time your movement past the stationary guard, drop the letter, and immediately exit.",
        },

        // ── Hard ──
        new()
        {
            Difficulty = Difficulty.Hard,
            CreateViolation = () => new AppearanceViolation(),
            StartPortal = PortalId.Portal1, ExitPortal = PortalId.Portal1,
            Checkpoints = new[] { Checkpoint.Canteen, Checkpoint.Bunzel2F },
            Tasks = new[]
            {
                ("makeup_quiz", "Take makeup quiz", "Bunzel 2F", 100),
                ("hard_drive", "Collect external hard drive", "Bunzel", 40),
                ("id_lanyard", "Collect blank ID lanyard", "Bunzel", 20),
            },
            Story = "With neon hair, you are highly visible. Navigate to Bunzel to take your quiz, grab the tech items, and extract safely through Portal 1.",
        },
        new()
        {
            Difficulty = Difficulty.Hard,
            CreateViolation = () => new IdViolation(),
            StartPortal = PortalId.Portal2, ExitPortal = PortalId.Portal2,
            Checkpoints = new[] { Checkpoint.Bunzel2F },
            Tasks = new[]
            {
                ("project_docs", "Submit final project documentation", "Bunzel 2F", 80),
                ("flash_drive", "Collect flash drive", "Bunzel 2F", 30),
            },
            Story = "No ID means immediate failure if caught. Sneak entirely through the back routes to the 2nd floor, submit your heavy project folder, grab your drive, and sneak back out.",
        },
    };
}
