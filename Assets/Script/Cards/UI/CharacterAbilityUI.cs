using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class CharacterAbilityUI : MonoBehaviour
{
    private sealed class AbilityEntry
    {
        public Button Button;
        public CharacterUnit Source;
        public AbilityData Ability;
    }

    [SerializeField] private Transform abilityButtonsContainer;
    [SerializeField] private Button abilityButtonPrefab;

    [Inject] private ActiveCharacterController activeCharacterController;
    [InjectOptional] private CharacterSkillController skillController;
    [InjectOptional] private ITokenPool tokenPool;

    private readonly List<AbilityEntry> entries = new();
    private CharacterUnit currentUnit;

    private void OnEnable()
    {
        if (skillController == null)
            skillController = FindObjectOfType<CharacterSkillController>();

        if (activeCharacterController != null)
        {
            activeCharacterController.LocalActiveCharacterChanged -= OnActiveCharacterChanged;
            activeCharacterController.LocalActiveCharacterChanged += OnActiveCharacterChanged;
        }

        if (tokenPool != null)
        {
            tokenPool.Changed -= RefreshInteractable;
            tokenPool.Changed += RefreshInteractable;
        }

        RefreshAbilities(activeCharacterController != null ? activeCharacterController.LocalActiveUnit : null);
    }

    private void OnDisable()
    {
        if (activeCharacterController != null)
            activeCharacterController.LocalActiveCharacterChanged -= OnActiveCharacterChanged;

        if (tokenPool != null)
            tokenPool.Changed -= RefreshInteractable;

        if (skillController != null)
            skillController.ResetSelection();

        ClearButtons();
        currentUnit = null;
    }

    private void Update()
    {
        if (activeCharacterController == null)
            return;

        CharacterUnit active = activeCharacterController.LocalActiveUnit;
        if (active != currentUnit)
            RefreshAbilities(active);

        RefreshInteractable();
    }

    public void RefreshAbilities(CharacterUnit activeUnit)
    {
        if (activeUnit == currentUnit && entries.Count > 0)
        {
            RefreshInteractable();
            return;
        }

        ClearButtons();
        currentUnit = activeUnit;

        if (activeUnit == null || !activeUnit.IsAlive || activeUnit.Data == null ||
            activeUnit.Data.Ability == null || abilityButtonsContainer == null || abilityButtonPrefab == null)
            return;

        AbilityData ability = activeUnit.Data.Ability;
        Button button = Instantiate(abilityButtonPrefab, abilityButtonsContainer);
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            string abilityName = !string.IsNullOrWhiteSpace(ability.AbilityName) ? ability.AbilityName : ability.name;
            label.text = abilityName + "  " + ability.Cost.Total;
        }

        AbilityEntry entry = new AbilityEntry
        {
            Button = button,
            Source = activeUnit,
            Ability = ability
        };

        button.interactable = CanUse(entry);
        button.onClick.AddListener(() => OnAbilityClicked(entry));
        entries.Add(entry);
    }

    private void OnAbilityClicked(AbilityEntry entry)
    {
        if (!CanUse(entry))
            return;

        skillController.TryActivate(entry.Source, entry.Ability);
        RefreshInteractable();
    }

    private bool CanUse(AbilityEntry entry)
    {
        if (entry == null || entry.Source == null || !entry.Source.IsAlive || entry.Ability == null)
            return false;

        if (activeCharacterController == null || !activeCharacterController.IsMyTurn)
            return false;

        if (tokenPool != null && !tokenPool.CanPay(entry.Ability.Cost))
            return false;

        return skillController != null && skillController.CanActivate(entry.Source, entry.Ability);
    }

    private void RefreshInteractable()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            AbilityEntry entry = entries[i];
            if (entry.Button != null)
                entry.Button.interactable = CanUse(entry);
        }
    }

    private void OnActiveCharacterChanged(CharacterUnit unit)
    {
        RefreshAbilities(unit);
    }

    private void ClearButtons()
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            Button button = entries[i].Button;
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                Destroy(button.gameObject);
            }
        }

        entries.Clear();
    }
}
