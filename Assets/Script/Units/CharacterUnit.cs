using System;
using System.Collections.Generic;
using UnityEngine;

public class CharacterUnit : MonoBehaviour, IDamageable, IHealable
{
    [SerializeField, Min(0)] private int maxPassives = 2;

    private sealed class TimedDamage
    {
        public float Amount;
        public int RemainingRounds;
        public CharacterUnit Source;
    }

    private sealed class TimedDamageBonus
    {
        public float Amount;
        public int RemainingRounds;
    }

    private readonly List<ActivePassive> passives = new();
    private readonly List<TimedDamage> damageOverTime = new();
    private readonly List<TimedDamageBonus> damageBonuses = new();

    public CharacterCardData Data { get; private set; }
    public int Level { get; private set; } = 1;
    public float CurrentHp { get; private set; }
    public float CurrentShield { get; private set; }
    public float MaxHp => Data != null ? Data.GetMaxHpAtLevel(Level) : 0f;
    public bool IsAlive => CurrentHp > 0f;
    public bool CanAttachPassive => IsAlive && passives.Count < maxPassives;
    public IReadOnlyList<ActivePassive> Passives => passives;
    public event Action<CharacterCardData> Initialized;
    public event Action<float, float> HpChanged;
    public event Action<float> ShieldChanged;
    public event Action<float, float, float> DamageReceived;
    public event Action<float> Healed;
    public event Action PassivesChanged;
    public event Action<CharacterUnit> Died;

    public void Initialize(CharacterCardData data, int level = 1)
    {
        if (data == null) return;

        Data = data;
        Level = Mathf.Max(1, level);
        CurrentHp = MaxHp;
        CurrentShield = 0f;
        passives.Clear();
        damageOverTime.Clear();
        damageBonuses.Clear();

        Initialized?.Invoke(data);
        HpChanged?.Invoke(CurrentHp, MaxHp);
        ShieldChanged?.Invoke(CurrentShield);
        PassivesChanged?.Invoke();

        if (TryGetComponent<CharacterUnitView>(out var view))
            view.BindUnit(this);
    }

    public float CalculateOutgoingDamage(float amount)
    {
        if (amount <= 0f) return 0f;

        for (int i = 0; i < damageBonuses.Count; i++)
        {
            if (damageBonuses[i] != null)
                amount += damageBonuses[i].Amount;
        }

        for (int i = 0; i < passives.Count; i++)
        {
            IReadOnlyList<PassiveEffect> effects = passives[i] != null ? passives[i].Effects : null;
            if (effects == null) continue;

            for (int j = 0; j < effects.Count; j++)
            {
                if (effects[j] != null)
                    amount = effects[j].ModifyOutgoingDamage(amount);
            }
        }

        return Mathf.Max(0f, amount);
    }

    public void TakeDamage(float amount, CharacterUnit attacker = null)
    {
        ReceiveDamage(amount, attacker, true);
    }

    private void ReceiveDamage(float amount, CharacterUnit attacker, bool allowThorns)
    {
        if (!IsAlive || amount <= 0f) return;

        for (int i = 0; i < passives.Count; i++)
        {
            IReadOnlyList<PassiveEffect> effects = passives[i] != null ? passives[i].Effects : null;
            if (effects == null) continue;

            for (int j = 0; j < effects.Count; j++)
            {
                if (effects[j] != null)
                    amount = effects[j].ModifyIncomingDamage(amount);
            }
        }

        amount = Mathf.Max(0f, amount);
        if (amount <= 0f) return;

        float absorbed = Mathf.Min(CurrentShield, amount);
        if (absorbed > 0f)
        {
            CurrentShield -= absorbed;
            amount -= absorbed;
            ShieldChanged?.Invoke(CurrentShield);
        }

        float healthDamage = Mathf.Min(CurrentHp, amount);
        float appliedDamage = absorbed + healthDamage;

        if (healthDamage > 0f)
            SetHp(CurrentHp - healthDamage);

        if (appliedDamage > 0f)
            DamageReceived?.Invoke(appliedDamage, absorbed, healthDamage);

        if (allowThorns && appliedDamage > 0f && attacker != null && attacker != this && attacker.IsAlive)
        {
            float reflected = 0f;

            for (int i = 0; i < passives.Count; i++)
            {
                IReadOnlyList<PassiveEffect> effects = passives[i] != null ? passives[i].Effects : null;
                if (effects == null) continue;

                for (int j = 0; j < effects.Count; j++)
                {
                    if (effects[j] != null)
                        reflected += effects[j].GetReflectedDamage(appliedDamage);
                }
            }

            if (reflected > 0f)
                attacker.ReceiveDamage(reflected, this, false);
        }

        if (!IsAlive)
            Died?.Invoke(this);
    }

    public void Heal(float amount)
    {
        if (!IsAlive || amount <= 0f) return;

        float previousHp = CurrentHp;
        SetHp(CurrentHp + amount);
        float restored = Mathf.Max(0f, CurrentHp - previousHp);

        if (restored > 0f)
            Healed?.Invoke(restored);
    }

    public void ApplyShield(float amount)
    {
        if (!IsAlive || amount <= 0f) return;

        float next = Mathf.Min(CurrentShield + amount, Mathf.Max(amount, MaxHp));
        if (next <= CurrentShield) return;
        CurrentShield = next;
        ShieldChanged?.Invoke(CurrentShield);
    }

    public void ApplyAuthoritativeState(int hpCenti, int shieldCenti)
    {
        if (Data == null || !IsAlive) return;

        int targetShield = Mathf.Max(0, shieldCenti);
        if (Mathf.RoundToInt(CurrentShield * 100f) != targetShield)
        {
            CurrentShield = targetShield / 100f;
            ShieldChanged?.Invoke(CurrentShield);
        }

        int targetHp = Mathf.Clamp(hpCenti, 0, Mathf.RoundToInt(MaxHp * 100f));
        if (Mathf.RoundToInt(CurrentHp * 100f) != targetHp)
        {
            SetHp(targetHp / 100f);
            if (!IsAlive)
                Died?.Invoke(this);
        }
    }

    public void ApplyDamageOverTime(float damagePerRound, int durationRounds, CharacterUnit source)
    {
        if (!IsAlive || damagePerRound <= 0f || durationRounds <= 0) return;

        float immediate = source != null && source.IsAlive
            ? source.CalculateOutgoingDamage(damagePerRound)
            : damagePerRound;

        TakeDamage(immediate, source);

        int remaining = durationRounds - 1;
        if (remaining <= 0 || !IsAlive) return;

        damageOverTime.Add(new TimedDamage
        {
            Amount = damagePerRound,
            RemainingRounds = remaining,
            Source = source
        });
    }

    public void ApplyDamageBonus(float amount, int durationRounds)
    {
        if (!IsAlive || amount <= 0f || durationRounds <= 0) return;

        damageBonuses.Add(new TimedDamageBonus
        {
            Amount = amount,
            RemainingRounds = durationRounds
        });
    }

    public bool CanAttachPassiveCard(PassiveCardData data)
    {
        if (!IsAlive || data == null || data.Effects == null || data.Effects.Count == 0) return false;
        if (CanAttachPassive) return true;

        for (int i = 0; i < passives.Count; i++)
        {
            if (passives[i] != null && passives[i].Data == data)
                return true;
        }

        return false;
    }

    public bool TryAttachPassive(PassiveCardData data)
    {
        if (!IsAlive || data == null || data.Effects == null || data.Effects.Count == 0) return false;

        for (int i = 0; i < passives.Count; i++)
        {
            if (passives[i] != null && passives[i].Data == data)
            {
                passives[i].Refresh(data.DurationRounds);
                PassivesChanged?.Invoke();
                return true;
            }
        }

        if (!CanAttachPassive) return false;
        passives.Add(new ActivePassive(data));
        PassivesChanged?.Invoke();
        return true;
    }

    public bool TryAttachPassive(PassiveEffect effect, int durationRounds)
    {
        if (!IsAlive || effect == null) return false;

        for (int i = 0; i < passives.Count; i++)
        {
            ActivePassive passive = passives[i];
            if (passive == null || passive.Effects == null) continue;

            for (int j = 0; j < passive.Effects.Count; j++)
            {
                if (passive.Effects[j] != effect) continue;
                passive.Refresh(durationRounds);
                PassivesChanged?.Invoke();
                return true;
            }
        }

        if (!CanAttachPassive) return false;
        passives.Add(new ActivePassive(effect, durationRounds));
        PassivesChanged?.Invoke();
        return true;
    }

    public void OnRoundStart()
    {
        if (!IsAlive) return;

        for (int i = damageOverTime.Count - 1; i >= 0; i--)
        {
            TimedDamage effect = damageOverTime[i];
            if (effect == null)
            {
                damageOverTime.RemoveAt(i);
                continue;
            }

            float damage = effect.Source != null && effect.Source.IsAlive
                ? effect.Source.CalculateOutgoingDamage(effect.Amount)
                : effect.Amount;

            TakeDamage(damage, effect.Source);
            effect.RemainingRounds--;
            if (effect.RemainingRounds <= 0)
                damageOverTime.RemoveAt(i);

            if (!IsAlive) return;
        }

        for (int i = damageBonuses.Count - 1; i >= 0; i--)
        {
            TimedDamageBonus effect = damageBonuses[i];
            if (effect == null)
            {
                damageBonuses.RemoveAt(i);
                continue;
            }

            effect.RemainingRounds--;
            if (effect.RemainingRounds <= 0)
                damageBonuses.RemoveAt(i);
        }

        bool removedAny = false;
        for (int i = passives.Count - 1; i >= 0; i--)
        {
            ActivePassive passive = passives[i];
            if (passive == null || passive.Effects == null)
            {
                passives.RemoveAt(i);
                removedAny = true;
                continue;
            }

            for (int j = 0; j < passive.Effects.Count; j++)
            {
                if (passive.Effects[j] != null)
                    passive.Effects[j].OnRoundStart(this);
            }

            if (!passive.Tick()) continue;
            passives.RemoveAt(i);
            removedAny = true;
        }

        if (removedAny) PassivesChanged?.Invoke();
    }

    private void SetHp(float value)
    {
        CurrentHp = Mathf.Clamp(value, 0f, MaxHp);
        HpChanged?.Invoke(CurrentHp, MaxHp);
    }

    private void OnDestroy()
    {
        Died = null;
        HpChanged = null;
        ShieldChanged = null;
        DamageReceived = null;
        Healed = null;
        Initialized = null;
        PassivesChanged = null;
    }
}
