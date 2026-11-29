public interface IDamageable { void TakeDamage(float amount, CharacterUnit attacker = null); }
public interface IHealable { void Heal(float amount); }

public interface IDeck
{
    CardData Draw();
    void Discard(CardData card);
}

public interface IHand
{
    bool HasSpace { get; }
    void Add(CardData card);
    void Remove(CardUI card);
    void DrawCards(IDeck deck, int count);
}
