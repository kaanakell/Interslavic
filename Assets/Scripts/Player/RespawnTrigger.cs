using UnityEngine;

/// <summary>
/// A trigger volume that sends the player back to a safe spot: water, out-of-bounds zones, pits.
/// Needs a collider with "Is Trigger" on. The player needs PlayerRespawn.
/// </summary>
public class RespawnTrigger : MonoBehaviour
{
    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerRespawn respawn = other.GetComponentInParent<PlayerRespawn>();
        if (respawn != null) respawn.RespawnToSafe();
    }
}
