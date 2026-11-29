using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class CharacterAbilityUI : MonoBehaviour
{
    [Header("UI Containers")]
    [SerializeField] private Transform abilityButtonsContainer;
    [SerializeField] private Button abilityButtonPrefab;

    [Inject] private PlayerBoard localBoard;
    [Inject] private ActiveCharacterController activeCharacterController;
    [Inject] private CharacterSkillController skillController;

    private readonly List<Button> spawnedButtons = new();
    private CharacterUnit currentActiveUnit;

    private void OnEnable()
    {
        if (localBoard != null)
        {
            SubscribeToActiveUnit();
        }
    }

    public void RefreshAbilities(CharacterUnit activeUnit)
    {
        currentActiveUnit = activeUnit;
        ClearButtons();

        if (activeUnit == null || !activeUnit.IsAlive || activeUnit.Data == null) return;

        var abilities = activeUnit.Data.Abilities;
        for (int i = 0; i < abilities.Count; i++)
        {
            var ability = abilities[i];
            var btn = Instantiate(abilityButtonPrefab, abilityButtonsContainer);

            int index = i;
            btn.onClick.AddListener(() => OnAbilityClicked(activeUnit, ability));
            spawnedButtons.Add(btn);
        }
    }

    private void OnAbilityClicked(CharacterUnit source, AbilityData ability)
    {
        if (!activeCharacterController.IsMyTurn) return;

        skillController.SelectAbility(source, ability);
    }

    private void ClearButtons()
    {
        foreach (var btn in spawnedButtons)
            if (btn != null) Destroy(btn.gameObject);
        spawnedButtons.Clear();
    }

    private void SubscribeToActiveUnit()
    {
    }
}