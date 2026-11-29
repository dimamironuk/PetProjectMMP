using UnityEngine;
using System.Collections.Generic;

public sealed class ActivePassive
{
    private bool permanent;
    private readonly List<PassiveEffect> effects = new();

    public PassiveCardData Data { get; }
    public IReadOnlyList<PassiveEffect> Effects => effects;
    public int RemainingRounds { get; private set; }

    public ActivePassive(PassiveCardData data)
    {
        Data = data;
        if (data != null && data.Effects != null)
        {
            for (int i = 0; i < data.Effects.Count; i++)
            {
                if (data.Effects[i] != null) effects.Add(data.Effects[i]);
            }
        }

        SetDuration(data != null ? data.DurationRounds : 0);
    }

    public ActivePassive(PassiveEffect effect, int durationRounds)
    {
        if (effect != null) effects.Add(effect);
        SetDuration(durationRounds);
    }

    public void Refresh(int durationRounds)
    {
        SetDuration(durationRounds);
    }

    public bool Tick()
    {
        if (permanent) return false;
        RemainingRounds--;
        return RemainingRounds <= 0;
    }

    private void SetDuration(int durationRounds)
    {
        permanent = durationRounds <= 0;
        RemainingRounds = Mathf.Max(0, durationRounds);
    }
}
