
using UnityEngine;

[RequireComponent(typeof(Combatant))]
[RequireComponent(typeof(SphereCollider))]
public class CombatEncounter : MonoBehaviour
{
    [Header("Encounter")]
    [SerializeField] private CombatManager combatManager;
    [SerializeField] private bool disableEnemyOnDefeat = true;

    [Header("Camera")]
    [SerializeField] private Transform cameraTarget;

    public Transform CameraTarget =>
        cameraTarget != null ? cameraTarget : transform;

    private Combatant combatant;
    private SphereCollider detectionTrigger;

    private bool defeated;
    private bool encounterStarted;

    public Combatant Combatant => combatant;
    public bool IsDefeated => defeated;

    private void Awake()
    {
        combatant = GetComponent<Combatant>();

        detectionTrigger = GetComponent<SphereCollider>();
        detectionTrigger.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (defeated || encounterStarted || combatManager == null)
            return;

        PlayerController player =
            other.GetComponentInParent<PlayerController>();

        if (player == null)
            return;

        encounterStarted = true;

        combatManager.BeginCombat(this, player);
    }

    public void ResetEncounterTrigger()
    {
        if (!defeated)
            encounterStarted = false;
    }

    public void MarkDefeated()
    {
        defeated = true;
        encounterStarted = true;

        if (disableEnemyOnDefeat)
            gameObject.SetActive(false);
    }
}
