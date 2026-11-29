using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class CharacterAbilityUI : MonoBehaviour
{
    [SerializeField] private Transform abilityButtonsContainer;
    [SerializeField] private Button abilityButtonPrefab;

    [Inject] private PlayerBoard localBoard;
    [Inject] private ActiveCharacterController activeCharacterController;
    [Inject] private CharacterSkillController skillController;

    private readonly List<Button> spawnedButtons = new();

    private void OnEnable()
    {
        SubscribeToActiveUnit();
    }

    private void OnDisable()
    {
        if (activeCharacterController != null)
            activeCharacterController.LocalActiveCharacterChanged -= OnActiveCharacterChanged;

        if (skillController != null)
            skillController.ResetSelection();
    }

    private void Update()
    {
        bool canUse = activeCharacterController != null && activeCharacterController.IsMyTurn;
        for (int i = 0; i < spawnedButtons.Count; i++)
        {
            if (spawnedButtons[i] != null)
                spawnedButtons[i].interactable = canUse;
        }
    }

    public void RefreshAbilities(CharacterUnit activeUnit)
    {
        ClearButtons();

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

        button.interactable = activeCharacterController != null && activeCharacterController.IsMyTurn;
        button.onClick.AddListener(() => OnAbilityClicked(activeUnit, ability));
        spawnedButtons.Add(button);
    }

    private void OnAbilityClicked(CharacterUnit source, AbilityData ability)
    {
        if (activeCharacterController == null || !activeCharacterController.IsMyTurn) return;
        skillController.SelectAbility(source, ability);
    }

    private void OnActiveCharacterChanged(CharacterUnit unit)
    {
        RefreshAbilities(unit);
    }

    private void ClearButtons()
    {
        for (int i = spawnedButtons.Count - 1; i >= 0; i--)
        {
            if (spawnedButtons[i] != null)
                Destroy(spawnedButtons[i].gameObject);
        }

        spawnedButtons.Clear();
    }

    private void SubscribeToActiveUnit()
    {
        if (activeCharacterController != null)
        {
            activeCharacterController.LocalActiveCharacterChanged -= OnActiveCharacterChanged;
            activeCharacterController.LocalActiveCharacterChanged += OnActiveCharacterChanged;
            RefreshAbilities(activeCharacterController.LocalActiveUnit);
            return;
        }

        if (localBoard != null)
        {
            foreach (CharacterUnit unit in localBoard.Characters)
            {
                if (unit != null && unit.IsAlive)
                {
                    RefreshAbilities(unit);
                    break;
                }
            }
        }
    }
}
