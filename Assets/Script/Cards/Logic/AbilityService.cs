using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class AbilityService
{
    private readonly ITokenPool tokens;
    private IDeck deck;
    private IHand hand;

    public event Action<CharacterUnit, AbilityData> AbilityUsed;

    public AbilityService(ITokenPool tokens)
    {
        this.tokens = tokens;
    }

    [Inject]
    public void Initialize([InjectOptional] IDeck deck, [InjectOptional] IHand hand)
    {
        this.deck = deck;
        this.hand = hand;
    }

    public bool CanPay(AbilityData ability)
    {
        return ability != null && tokens != null && tokens.CanPay(ability.Cost);
    }

    public bool TryPay(AbilityData ability)
    {
        return ability != null && tokens != null && tokens.TryPay(ability.Cost);
    }

    public bool CanUse(CharacterUnit source, AbilityData ability, CharacterUnit target)
    {
        if (source == null || !source.IsAlive || ability == null || !CanPay(ability)) return false;

        switch (ability.TargetType)
        {
            case AbilityTargetType.Self:
            case AbilityTargetType.AllAllies:
            case AbilityTargetType.AllEnemies:
                return true;
            case AbilityTargetType.EnemyActive:
            case AbilityTargetType.AllyActive:
            default:
                return target != null && target.IsAlive;
        }
    }

    public bool TryUse(CharacterUnit source, AbilityData ability, CharacterUnit target)
    {
        if (!CanUse(source, ability, target) || !TryPay(ability)) return false;

        CharacterUnit actualTarget = ability.TargetType == AbilityTargetType.Self ? source : target;
        List<CharacterUnit> targets = new List<CharacterUnit>();
        AddAliveUnique(targets, actualTarget);
        ApplyAbilityEffects(source, ability, targets, null, null, tokens, true, deck, hand);
        AbilityUsed?.Invoke(source, ability);
        return true;
    }

    public bool TryUseTargets(
        CharacterUnit source,
        AbilityData ability,
        IReadOnlyList<CharacterUnit> effectTargets,
        IReadOnlyList<CharacterUnit> ignoredLegacyPassiveTargets = null,
        IBoard sourceBoard = null,
        IBoard opponentBoard = null)
    {
        if (source == null || !source.IsAlive || ability == null || !CanPay(ability)) return false;

        if ((effectTargets == null || effectTargets.Count == 0) && ability.TargetType != AbilityTargetType.Self)
            return false;

        if (!TryPay(ability)) return false;

        if ((effectTargets == null || effectTargets.Count == 0) && ability.TargetType == AbilityTargetType.Self)
            effectTargets = new List<CharacterUnit> { source };

        ApplyAbilityEffects(source, ability, effectTargets, sourceBoard, opponentBoard, tokens, true, deck, hand);
        AbilityUsed?.Invoke(source, ability);
        return true;
    }

    public static void ApplyTo(CharacterUnit target, AbilityData ability)
    {
        ApplyEffectsToTarget(null, target, ability, null, true);
    }

    public static void ApplyTo(
        CharacterUnit source,
        CharacterUnit target,
        AbilityData ability,
        ITokenPool tokenPool = null,
        bool isSourceLocal = true,
        IDeck deck = null,
        IHand hand = null)
    {
        ApplyEffectsToTarget(source, target, ability, tokenPool, isSourceLocal, deck, hand);
    }

    public static void ApplyAbilityEffects(
        CharacterUnit source,
        AbilityData ability,
        IReadOnlyList<CharacterUnit> abilityTargets,
        IBoard sourceBoard,
        IBoard opponentBoard,
        ITokenPool tokenPool = null,
        bool isSourceLocal = true,
        IDeck deck = null,
        IHand hand = null)
    {
        if (ability == null || ability.Effects == null) return;

        int abilityLevel = source != null ? source.Level : 1;

        for (int i = 0; i < ability.Effects.Count; i++)
        {
            CardEffectData effect = ability.Effects[i];
            if (effect == null) continue;

            List<CharacterUnit> targets = ResolveEffectTargets(
                effect.TargetMode, source, abilityTargets, sourceBoard, opponentBoard);

            for (int j = 0; j < targets.Count; j++)
                ApplySingleEffect(source, targets[j], effect, tokenPool, isSourceLocal, deck, hand, abilityLevel);
        }
    }

    public static void ApplyEffectsToTarget(
        CharacterUnit source,
        CharacterUnit target,
        AbilityData ability,
        ITokenPool tokenPool = null,
        bool isSourceLocal = true,
        IDeck deck = null,
        IHand hand = null)
    {
        if (target == null || !target.IsAlive || ability == null) return;
        int abilityLevel = source != null ? source.Level : 1;
        ApplyEffectsToList(source, target, ability.Effects, tokenPool, isSourceLocal, deck, hand, abilityLevel);
    }

    public static void ApplyEffectsToTargets(
        CharacterUnit source,
        IReadOnlyList<CharacterUnit> targets,
        IReadOnlyList<CardEffectData> effects,
        ITokenPool tokenPool = null,
        bool isSourceLocal = true,
        IDeck deck = null,
        IHand hand = null,
        int abilityLevel = 1)
    {
        if (targets == null || effects == null) return;

        for (int i = 0; i < targets.Count; i++)
        {
            CharacterUnit target = targets[i];
            if (target != null && target.IsAlive)
                ApplyEffectsToList(source, target, effects, tokenPool, isSourceLocal, deck, hand, abilityLevel);
        }
    }

    public static void ApplyEffectsToList(
        CharacterUnit source,
        CharacterUnit target,
        IReadOnlyList<CardEffectData> effects,
        ITokenPool tokenPool = null,
        bool isSourceLocal = true,
        IDeck deck = null,
        IHand hand = null,
        int abilityLevel = 1)
    {
        if (target == null || !target.IsAlive || effects == null) return;

        Vector3 direction = source != null
            ? target.transform.position - source.transform.position
            : target.transform.forward;

        CardEffectContext context = new CardEffectContext(
            source, target, target.transform.position, direction, tokenPool, deck, hand, isSourceLocal, abilityLevel);

        for (int i = 0; i < effects.Count; i++)
            effects[i]?.Apply(context);
    }

    private static List<CharacterUnit> ResolveEffectTargets(
        CardEffectTargetMode targetMode,
        CharacterUnit source,
        IReadOnlyList<CharacterUnit> abilityTargets,
        IBoard sourceBoard,
        IBoard opponentBoard)
    {
        List<CharacterUnit> result = new List<CharacterUnit>();

        switch (targetMode)
        {
            case CardEffectTargetMode.Self:
                AddAliveUnique(result, source);
                break;

            case CardEffectTargetMode.AllAllies:
                AddBoardUnits(result, sourceBoard);
                if (result.Count == 0) AddAliveUnique(result, source);
                break;

            case CardEffectTargetMode.AllEnemies:
                AddBoardUnits(result, opponentBoard);
                break;

            case CardEffectTargetMode.AbilityTarget:
            default:
                if (abilityTargets != null)
                {
                    for (int i = 0; i < abilityTargets.Count; i++)
                        AddAliveUnique(result, abilityTargets[i]);
                }
                break;
        }

        return result;
    }

    private static void AddBoardUnits(List<CharacterUnit> targets, IBoard board)
    {
        if (targets == null || board == null) return;
        foreach (CharacterUnit unit in board.Characters)
            AddAliveUnique(targets, unit);
    }

    private static void AddAliveUnique(List<CharacterUnit> targets, CharacterUnit unit)
    {
        if (targets == null || unit == null || !unit.IsAlive || targets.Contains(unit)) return;
        targets.Add(unit);
    }

    private static void ApplySingleEffect(
        CharacterUnit source,
        CharacterUnit target,
        CardEffectData effect,
        ITokenPool tokenPool,
        bool isSourceLocal,
        IDeck deck,
        IHand hand,
        int abilityLevel)
    {
        if (target == null || !target.IsAlive || effect == null) return;

        Vector3 direction = source != null
            ? target.transform.position - source.transform.position
            : target.transform.forward;

        CardEffectContext context = new CardEffectContext(
            source, target, target.transform.position, direction, tokenPool, deck, hand, isSourceLocal, abilityLevel);

        effect.Apply(context);
    }
}
