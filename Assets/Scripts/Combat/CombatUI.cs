
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CombatUI : MonoBehaviour
{
    [Header("Main Panels")]
    [SerializeField] private GameObject combatPanel;
    [SerializeField] private GameObject actionPanel;
    [SerializeField] private GameObject wordChoicePanel;
    [SerializeField] private GameObject resultPanel;

    [Header("Text")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text wordPromptText;
    [SerializeField] private TMP_Text playerHealthText;
    [SerializeField] private TMP_Text enemyHealthText;
    [SerializeField] private TMP_Text resultText;

    [Header("Action Buttons")]
    [SerializeField] private Button attackButton;
    [SerializeField] private Button defenseButton;
    [SerializeField] private Button fleeButton;

    [Header("Word Choices")]
    [SerializeField] private Transform wordButtonContainer;
    [SerializeField] private Button wordButtonPrefab;

    [Header("Result")]
    [SerializeField] private Button continueButton;

    private CombatManager combatManager;

    private readonly List<GameObject> spawnedWordButtons =
        new List<GameObject>();

    private Action<CombatWordOption> wordSelectionCallback;

    private void Awake()
    {
        Close();
    }

    public void Initialize(CombatManager manager)
    {
        combatManager = manager;
        BindButtons();
    }

    private void BindButtons()
    {
        if (attackButton != null)
        {
            attackButton.onClick.RemoveAllListeners();
            attackButton.onClick.AddListener(
                combatManager.ChooseAttack);
        }

        if (defenseButton != null)
        {
            defenseButton.onClick.RemoveAllListeners();
            defenseButton.onClick.AddListener(
                combatManager.ChooseDefense);
        }

        if (fleeButton != null)
        {
            fleeButton.onClick.RemoveAllListeners();
            fleeButton.onClick.AddListener(
                combatManager.ChooseFlee);
        }

        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(
                combatManager.CloseResult);
        }
    }

    // --------------------------------------------------
    // MAIN PANEL
    // --------------------------------------------------

    public void ShowCombat()
    {
        if (combatPanel != null)
            combatPanel.SetActive(true);

        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (wordChoicePanel != null)
            wordChoicePanel.SetActive(false);

        if (actionPanel != null)
            actionPanel.SetActive(true);

        if (messageText != null)
            messageText.gameObject.SetActive(true);
    }

    public void Close()
    {
        ClearWordButtons();

        if (combatPanel != null)
            combatPanel.SetActive(false);

        if (actionPanel != null)
            actionPanel.SetActive(false);

        if (wordChoicePanel != null)
            wordChoicePanel.SetActive(false);

        if (resultPanel != null)
            resultPanel.SetActive(false);
    }

    public void SetMessage(string message)
    {
        if (messageText != null)
            messageText.text = message;
    }

    public void ShowActionButtons(bool visible)
    {
        if (actionPanel != null)
            actionPanel.SetActive(visible);
    }

    // --------------------------------------------------
    // HEALTH
    // --------------------------------------------------

    public void UpdateHealth(
        int playerCurrent,
        int playerMax,
        int enemyCurrent,
        int enemyMax)
    {
        if (playerHealthText != null)
        {
            playerHealthText.text =
                $"Player HP: {playerCurrent}/{playerMax}";
        }

        if (enemyHealthText != null)
        {
            enemyHealthText.text =
                $"Enemy HP: {enemyCurrent}/{enemyMax}";
        }
    }

    // --------------------------------------------------
    // WORD CHOICES
    // --------------------------------------------------

    public void ShowWordChoices(
        string prompt,
        List<CombatWordOption> options,
        Action<CombatWordOption> callback)
    {
        ClearWordButtons();

        wordSelectionCallback = callback;

        if (wordPromptText != null)
            wordPromptText.text = prompt;

        if (actionPanel != null)
            actionPanel.SetActive(false);

        if (wordChoicePanel != null)
            wordChoicePanel.SetActive(true);

        if (wordButtonPrefab == null ||
            wordButtonContainer == null)
        {
            Debug.LogError(
                "CombatUI: Word button prefab or container is missing.");
            return;
        }

        foreach (CombatWordOption option in options)
        {
            Button newButton = Instantiate(
                wordButtonPrefab,
                wordButtonContainer);

            TMP_Text buttonText =
                newButton.GetComponentInChildren<TMP_Text>();

            if (buttonText != null)
            {
                buttonText.text =
                    $"{option.Word}\n<color=#BDBDBD>({option.EnglishMeaning})</color>";
            }

            CombatWordOption selectedOption = option;

            newButton.onClick.AddListener(() =>
            {
                wordSelectionCallback?.Invoke(selectedOption);
            });

            spawnedWordButtons.Add(newButton.gameObject);
        }
    }

    public void HideWordChoices()
    {
        ClearWordButtons();

        if (wordChoicePanel != null)
            wordChoicePanel.SetActive(false);
    }

    private void ClearWordButtons()
    {
        foreach (GameObject button in spawnedWordButtons)
        {
            if (button != null)
                Destroy(button);
        }

        spawnedWordButtons.Clear();
        wordSelectionCallback = null;
    }

    // --------------------------------------------------
    // RESULT
    // --------------------------------------------------


    public void ShowResult(string message, bool playerDefeated)
    {
        if (combatPanel != null)
            combatPanel.SetActive(true);

        if (actionPanel != null)
            actionPanel.SetActive(false);

        if (wordChoicePanel != null)
            wordChoicePanel.SetActive(false);

        if (messageText != null)
            messageText.gameObject.SetActive(false);

        if (resultPanel != null)
            resultPanel.SetActive(true);

        if (resultText != null)
            resultText.text = message;

        if (continueButton != null)
        {
            TMP_Text buttonText =
                continueButton.GetComponentInChildren<TMP_Text>();

            if (buttonText != null)
                buttonText.text = playerDefeated ? "Retry" : "Continue";
        }
    }

}
