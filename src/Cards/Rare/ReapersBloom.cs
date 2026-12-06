using System.Runtime.CompilerServices;
using Godot;
using LadyAvalon.Potions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class ReapersBloom : ModCardTemplate
{
    public const string DesignId = "R015";
    public ReapersBloom() : base(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R015_Reaper's Bloom.png";
    private static readonly ConditionalWeakTable<CardPlay, HashSet<Creature>> RewardedKills = new();
    internal const string RewardIconPath = "res://LadyAvalon/images/powers/thumbnail/S029_Reaper's Bloom.png";
    internal const string RewardBigIconPath = "res://LadyAvalon/images/powers/large/S029_Reaper's Bloom.png";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(10, ValueProp.Move)];
    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Fatal),
        new HoverTip(TitleLocString, new LocString("cards", Id.Entry + ".killReward"),
            ResourceLoader.Load<Texture2D>(RewardBigIconPath) ?? ResourceLoader.Load<Texture2D>(RewardIconPath))
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Reaper's Bloom requires an enemy target.");
        if (CanTriggerFatal(target))
            RewardedKills.GetValue(cardPlay, static _ => []);
        var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .Targeting(target).WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        RewardForKills(cardPlay, attack);
    }

    internal void RewardForKills(CardPlay play, AttackCommand attack)
    {
        if (!RewardedKills.TryGetValue(play, out var rewarded) ||
            play.Player.RunState.CurrentRoom is not CombatRoom room) return;
        foreach (var enemy in GetEnemyKills(attack.Results.SelectMany(hits => hits)))
        {
            if (rewarded.Add(enemy))
                room.AddExtraReward(play.Player, new PotionReward(ModelDb.Potion<AvalonsBlend>().ToMutable(), play.Player));
        }
    }

    // The native Fatal check reads the target's powers before damage can remove them.
    internal static bool CanTriggerFatal(Creature target) =>
        target.Side == CombatSide.Enemy && target.Powers.All(power => power.ShouldOwnerDeathTriggerFatal());

    internal static IEnumerable<Creature> GetEnemyKills(IEnumerable<DamageResult> results) =>
        results.Where(hit => hit.WasTargetKilled && hit.Receiver.Side == CombatSide.Enemy)
            .Select(hit => hit.Receiver).Distinct();

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}
