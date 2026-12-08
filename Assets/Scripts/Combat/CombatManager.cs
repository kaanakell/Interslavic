using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;

public class CombatManager : MonoBehaviour
{
    private enum CombatState
    {
        Inactive,
        PlayerTurn,
        ChoosingAttackWord,
        ChoosingDefenseWord,
        EnemyTurn,
        Result
    }

    [Header("References")]
    [SerializeField] private CombatUI combatUI;
    [SerializeField] private CombatWordDatabase wordDatabase;

    [Header("Combat Settings")]
    [SerializeField, Range(0f, 1f)]
    private float fleeChance = 0.7f;

    [SerializeField, Range(0f, 1f)]
    private float defenseReduction = 0.5f;

    private CombatState state = CombatState.Inactive;

    private CombatEncounter currentEncounter;
    private Combatant playerCombatant;
    private Combatant enemyCombatant;

    private PlayerController activePlayerController;
    private PlayerInteractor activeInteractor;
    [SerializeField] private CombatPresentationController presentationController;


    private bool defending;
    private bool playerWasDefeated;

    public event System.Action<CombatEncounter> EncounterWon;

    public bool IsCombatActive =>
        state != CombatState.Inactive;


    private void Awake()
    {
        if (combatUI == null)
        {
            Debug.LogError("CombatManager: CombatUI is not assigned.");
        }
        else
        {
            combatUI.Initialize(this);
        }

        if (wordDatabase == null)
        {
            Debug.LogError("CombatManager: WordDatabase is not assigned.");
        }
    }


    public void BeginCombat(
        CombatEncounter encounter,
        PlayerController player)
    {
        if (state != CombatState.Inactive)
            return;

        if (encounter == null || player == null)
            return;

        if (combatUI == null || wordDatabase == null)
        {
            Debug.LogError(
                "CombatManager cannot start: missing UI or word database.");
            return;
        }

        Combatant detectedPlayerCombatant =
            player.GetComponent<Combatant>();

        if (detectedPlayerCombatant == null)
        {
            detectedPlayerCombatant =
                player.GetComponentInChildren<Combatant>();
        }

        if (detectedPlayerCombatant == null)
        {
            Debug.LogError(
                "Player does not have a Combatant component.");
            return;
        }

        if (!detectedPlayerCombatant.IsAlive ||
            !encounter.Combatant.IsAlive)
        {
            return;
        }

        currentEncounter = encounter;
        playerCombatant = detectedPlayerCombatant;
        enemyCombatant = encounter.Combatant;

        activePlayerController = player;

        activeInteractor =
            player.GetComponent<PlayerInteractor>();

        if (activeInteractor == null)
        {
            activeInteractor =
                player.GetComponentInChildren<PlayerInteractor>();
        }

        defending = false;
        state = CombatState.PlayerTurn;

        activePlayerController.InputEnabled = false;

        if (activeInteractor != null)
            activeInteractor.enabled = false;

        StartCoroutine(BeginCombatPresentation());

        Debug.Log("Combat started.");
    }

    private IEnumerator BeginCombatPresentation()
    {
        if (presentationController != null)
        {
            yield return StartCoroutine(
                presentationController.EnterCombat(
                    activePlayerController.transform,
                    currentEncounter.transform,
                    currentEncounter.CameraTarget));
        }

        combatUI.ShowCombat();
        RefreshHealthUI();
        combatUI.SetMessage("A battle has begun!");
        combatUI.ShowActionButtons(true);
    }

    // --------------------------------------------------
    // PLAYER ACTIONS
    // --------------------------------------------------

    public void ChooseAttack()
    {
        if (state != CombatState.PlayerTurn)
            return;

        state = CombatState.ChoosingAttackWord;

        List<CombatWordOption> options =
            wordDatabase.GetAttackOptions();

        if (options.Count != 4)
        {
            Debug.LogError("Failed to generate attack options.");
            state = CombatState.PlayerTurn;
            return;
        }

        combatUI.ShowActionButtons(false);

        combatUI.ShowWordChoices(
            "Choose a word related to ATTACK:",
            options,
            OnWordSelected);
    }

    public void ChooseDefense()
    {
        if (state != CombatState.PlayerTurn)
            return;

        state = CombatState.ChoosingDefenseWord;

        List<CombatWordOption> options =
            wordDatabase.GetDefenseOptions();

        if (options.Count != 4)
        {
            Debug.LogError("Failed to generate defense options.");
            state = CombatState.PlayerTurn;
            return;
        }

        combatUI.ShowActionButtons(false);

        combatUI.ShowWordChoices(
            "Choose a word related to DEFENSE:",
            options,
            OnWordSelected);
    }

    public void ChooseFlee()
    {
        if (state != CombatState.PlayerTurn)
            return;

        combatUI.ShowActionButtons(false);

        if (Random.value <= fleeChance)
        {
            FinishBattle(
                "You successfully escaped!",
                false);
        }
        else
        {
            combatUI.SetMessage(
                "You failed to escape!");

            EnemyTurn();
        }
    }

    // --------------------------------------------------
    // WORD SELECTION
    // --------------------------------------------------


    private void OnWordSelected(CombatWordOption option)
    {
        if (option == null)
            return;

        if (state != CombatState.ChoosingAttackWord &&
            state != CombatState.ChoosingDefenseWord)
            return;

        bool wasAttack =
            state == CombatState.ChoosingAttackWord;

        combatUI.HideWordChoices();

        if (option.IsCorrect)
        {
            if (wasAttack)
            {
                StartCoroutine(ResolvePlayerAttack());
                return;
            }

            defending = true;
            combatUI.SetMessage("Correct! You prepared your defense.");
        }
        else
        {
            if (wasAttack)
            {
                combatUI.SetMessage("Incorrect word! Your attack failed.");
            }
            else
            {
                combatUI.SetMessage("Incorrect word! Your defense failed.");
                defending = false;
            }
        }

        EnemyTurn();
    }


    private IEnumerator ResolvePlayerAttack()
    {
        state = CombatState.EnemyTurn;
        combatUI.ShowActionButtons(false);

        if (presentationController != null)
            yield return presentationController.PlayPlayerAttack();

        if (enemyCombatant == null || !enemyCombatant.IsAlive)
            yield break;

        int damage = playerCombatant.AttackDamage;

        enemyCombatant.TakeDamage(damage);
        RefreshHealthUI();

        if (!enemyCombatant.IsAlive)
        {
            FinishBattle("Victory! You defeated the enemy.", true);
            yield break;
        }

        combatUI.SetMessage(
            $"Correct! You dealt {damage} damage.");

        EnemyTurn();
    }


    // --------------------------------------------------
    // ENEMY TURN
    // --------------------------------------------------


    private void EnemyTurn()
    {
        if (state == CombatState.Inactive ||
            state == CombatState.Result)
            return;

        state = CombatState.EnemyTurn;

        StartCoroutine(ResolveEnemyTurn());
    }


    private IEnumerator ResolveEnemyTurn()
    {
        combatUI.ShowActionButtons(false);
        combatUI.HideWordChoices();

        if (enemyCombatant == null ||
            playerCombatant == null ||
            !enemyCombatant.IsAlive ||
            !playerCombatant.IsAlive)
            yield break;

        bool wasDefending = defending;
        defending = false;

        int damage = enemyCombatant.AttackDamage;

        if (wasDefending)
        {
            damage = Mathf.CeilToInt(
                damage * (1f - defenseReduction));
        }

        if (presentationController != null)
        {
            yield return presentationController.PlayEnemyAttack(
                wasDefending);
        }

        playerCombatant.TakeDamage(damage);
        RefreshHealthUI();

        if (!playerCombatant.IsAlive)
        {
            FinishBattle(
                "Defeat! You have been defeated.",
                false);

            yield break;
        }

        if (wasDefending)
        {
            combatUI.SetMessage(
                $"You blocked the attack! You received {damage} damage.");
        }
        else
        {
            combatUI.SetMessage(
                $"The enemy attacks and deals {damage} damage.");
        }

        state = CombatState.PlayerTurn;
        combatUI.ShowActionButtons(true);
    }

    // --------------------------------------------------
    // BATTLE RESULT
    // --------------------------------------------------


    private void FinishBattle(string resultMessage, bool victory)
    {
        if (state == CombatState.Result ||
            state == CombatState.Inactive)
            return;

        state = CombatState.Result;

        playerWasDefeated =
            playerCombatant != null && !playerCombatant.IsAlive;

        combatUI.ShowActionButtons(false);
        combatUI.HideWordChoices();

        if (victory && currentEncounter != null)
            currentEncounter.MarkDefeated();

        combatUI.ShowResult(resultMessage, playerWasDefeated);
    }



    public void CloseResult()
    {
        if (state != CombatState.Result)
            return;

        CombatEncounter finishedEncounter = currentEncounter;

        // Recover the player and enemy after defeat.
        if (playerWasDefeated)
        {
            if (playerCombatant != null)
                playerCombatant.ResetHealth();

            if (enemyCombatant != null)
                enemyCombatant.ResetHealth();
        }

        state = CombatState.Inactive;
        defending = false;
        playerWasDefeated = false;

        if (presentationController != null)
            presentationController.ExitCombat();

        combatUI.Close();

        if (activePlayerController != null)
            activePlayerController.InputEnabled = true;

        if (activeInteractor != null)
            activeInteractor.enabled = true;

        if (finishedEncounter != null)
        {
            if (finishedEncounter.IsDefeated)
                EncounterWon?.Invoke(finishedEncounter);
            else
                finishedEncounter.ResetEncounterTrigger();
        }

        currentEncounter = null;
        playerCombatant = null;
        enemyCombatant = null;
        activePlayerController = null;
        activeInteractor = null;
    }


    // --------------------------------------------------
    // UI
    // --------------------------------------------------

    private void RefreshHealthUI()
    {
        if (playerCombatant != null &&
            enemyCombatant != null)
        {
            combatUI.UpdateHealth(
                playerCombatant.CurrentHealth,
                playerCombatant.MaxHealth,
                enemyCombatant.CurrentHealth,
                enemyCombatant.MaxHealth);
        }
    }
}
