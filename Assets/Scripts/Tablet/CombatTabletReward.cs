using UnityEngine;

/// <summary>
/// Reveals a tablet piece after a specific monster was defeated and the result screen was closed.
/// Put it on an object that is NOT the monster (the monster deactivates itself when defeated).
/// Needs the small CombatManager.EncounterWon event (see the setup notes).
/// </summary>
public class CombatTabletReward : MonoBehaviour
{
    [SerializeField] private CombatManager combatManager;
    [SerializeField] private CombatEncounter encounter;
    [SerializeField] private TabletReveal reward;

    private void OnEnable()
    {
        if (combatManager != null) combatManager.EncounterWon += OnEncounterWon;
    }

    private void OnDisable()
    {
        if (combatManager != null) combatManager.EncounterWon -= OnEncounterWon;
    }

    private void OnEncounterWon(CombatEncounter won)
    {
        if (won == encounter && reward != null)
            reward.Reveal();
    }
}
