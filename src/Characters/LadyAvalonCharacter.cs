using Godot;
using MegaCrit.Sts2.Core.Models;
using LadyAvalon.Cards.Starter;
using MegaCrit.Sts2.Core.Entities.Characters;
using LadyAvalon.Relics;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Characters;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine.Backends;

namespace LadyAvalon;


[RegisterCharacter]
public sealed class LadyAvalonCharacter
    : ModCharacterTemplate<
        LadyAvalonCardPool,
        LadyAvalonRelicPool,
        LadyAvalonPotionPool>
{
    protected override IEnumerable<CardModel> LocalStartingDeck => [
        ModelDb.Card<LadyAvalonStrike>(), ModelDb.Card<LadyAvalonStrike>(),
        ModelDb.Card<LadyAvalonStrike>(), ModelDb.Card<LadyAvalonStrike>(),
        ModelDb.Card<LadyAvalonDefend>(), ModelDb.Card<LadyAvalonDefend>(),
        ModelDb.Card<LadyAvalonDefend>(), ModelDb.Card<LadyAvalonDefend>(),
        ModelDb.Card<DreamInvitation>(), ModelDb.Card<NightmareWhisper>()
    ];

    public override Color NameColor => new(0.72f, 0.58f, 0.85f);
    public override CharacterGender Gender => CharacterGender.Feminine;
    public override int StartingHp => 75;
    public override int StartingGold => 99;
    public override float AttackAnimDelay => 0.08f;
    public override float CastAnimDelay => 0f;
    public override List<string> GetArchitectAttackVfx() => [];

    // Character select reads StartingRelics[0]; verify this again for v0.114.0.
    // Flower Wand is Lady Avalon's starting relic.
    protected override IEnumerable<Type> StartingRelicTypes => [typeof(FlowerWand)];

    public override string? PlaceholderCharacterId => "ironclad";
    public override string? CustomIconTexturePath =>
        "res://LadyAvalon/images/ui/lady_avalon_hud_icon.png";
    public override string? CustomIconPath => CustomIconTexturePath;
    public override string? CustomCharacterSelectBgPath =>
        "res://LadyAvalon/images/characters/lady_avalon_character_select_bg.png";
    public override string? CustomCharacterSelectIconPath =>
        "res://LadyAvalon/images/characters/lady_avalon_character_select_icon.png";
    public override string? CustomCharacterSelectLockedIconPath => CustomCharacterSelectIconPath;
    public override string? CustomVisualsPath =>
        "res://LadyAvalon/images/characters/lady_avalon_combat.tscn";
    public override string? CustomRestSiteAnimPath =>
        "res://LadyAvalon/images/characters/lady_avalon_rest_site.tscn";

    public override bool RequiresEpochAndTimeline => true;

    protected override ModAnimStateMachine? SetupCustomCombatAnimationStateMachine(
        Node visualsRoot, CharacterModel character)
    {
        if (visualsRoot.FindChild("AnimationPlayer", recursive: true, owned: false) is not AnimationPlayer player)
            return null;

        return ModAnimStateMachineBuilder.Create()
            .AddState("idle", loop: true).AsInitial().Done()
            .AddState("attack", loop: false).WithNext("idle").Done()
            .AddState("hit", loop: false).WithNext("idle").Done()
            .AddAnyState("Idle", "idle")
            .AddAnyState("Attack", "attack")
            .AddAnyState("Hit", "hit")
            .Build(new GodotAnimationPlayerBackend(player));
    }
}






