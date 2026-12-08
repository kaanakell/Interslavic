using System.Collections;
using UnityEngine;
using Unity.Cinemachine;

public class CombatPresentationController : MonoBehaviour
{
    [Header("Cinemachine Cameras")]
    [SerializeField] private CinemachineCamera explorationCamera;
    [SerializeField] private CinemachineCamera combatCamera;

    [Header("Camera Input")]
    [SerializeField] private CinemachineInputAxisController explorationCameraInput;

    [Header("Target Group")]
    [SerializeField] private CinemachineTargetGroup combatTargetGroup;
    [SerializeField] private Transform playerCameraTarget;

    [Header("Character Rotation")]
    [SerializeField, Min(0.01f)] private float rotationDuration = 0.4f;
    [Tooltip("The child object PlayerController turns (the same one assigned as Visuals there).")]
    [SerializeField] private Transform playerVisuals;

    [Header("Target Group Settings")]
    [SerializeField, Min(0.01f)] private float targetRadius = 0.5f;
    [SerializeField, Min(0.01f)] private float targetWeight = 1f;

    [Header("Attack Effects")]
    [SerializeField] private GameObject playerAttackEffect;
    [SerializeField] private GameObject enemyAttackEffect;
    [SerializeField] private GameObject impactEffect;

    [Header("Defense Effects")]
    [SerializeField] private GameObject shieldEffect;

    [Header("Attack Movement")]
    [SerializeField, Min(0f)] private float playerLungeDistance = 0.65f;
    [SerializeField, Min(0f)] private float enemyLungeDistance = 0.5f;
    [SerializeField, Min(0f)] private float minimumAttackDistance = 0.9f;
    [SerializeField, Min(0.01f)] private float lungeDuration = 0.18f;
    [SerializeField, Min(0.01f)] private float returnDuration = 0.18f;

    [Header("Defense Movement")]
    [SerializeField] private float sidestepDistance = 0.4f;
    [SerializeField] private float backwardStepDistance = 0.2f;
    [SerializeField, Min(0.01f)] private float sidestepDuration = 0.18f;

    private Transform playerRoot;
    private Transform enemyRoot;

    // The transform that actually turns the player (Visuals child, or the root as a fallback).
    private Transform playerTurnTarget;

    private CharacterController playerCharacterController;

    private Quaternion originalPlayerRotation;
    private Quaternion originalEnemyRotation;

    private int originalExplorationPriority;
    private int originalCombatPriority;

    private bool presentationActive;

    public IEnumerator EnterCombat(
        Transform player,
        Transform enemy,
        Transform enemyCameraTarget)
    {
        if (presentationActive)
            yield break;

        if (player == null || enemy == null)
        {
            Debug.LogError("CombatPresentationController: Missing character reference.");
            yield break;
        }

        if (combatTargetGroup == null ||
            explorationCamera == null ||
            combatCamera == null ||
            playerCameraTarget == null)
        {
            Debug.LogError("CombatPresentationController: Camera references are incomplete.");
            yield break;
        }

        playerRoot = player;
        enemyRoot = enemy;

        playerTurnTarget = playerVisuals != null ? playerVisuals : playerRoot;

        playerCharacterController =
            playerRoot.GetComponent<CharacterController>();

        originalPlayerRotation = playerTurnTarget.rotation;
        originalEnemyRotation = enemyRoot.rotation;

        originalExplorationPriority = explorationCamera.Priority.Value;
        originalCombatPriority = combatCamera.Priority.Value;

        presentationActive = true;

        if (explorationCameraInput != null)
            explorationCameraInput.enabled = false;

        combatTargetGroup.Targets.Clear();

        combatTargetGroup.AddMember(
            playerCameraTarget,
            targetWeight,
            targetRadius);

        combatTargetGroup.AddMember(
            enemyCameraTarget != null ? enemyCameraTarget : enemyRoot,
            targetWeight,
            targetRadius);

        combatTargetGroup.DoUpdate();

        combatCamera.Priority.Value = originalExplorationPriority + 10;

        Vector3 directionToEnemy =
            enemyRoot.position - playerRoot.position;

        directionToEnemy.y = 0f;

        if (directionToEnemy.sqrMagnitude < 0.0001f)
            directionToEnemy = playerRoot.forward;

        directionToEnemy.Normalize();

        Quaternion playerTargetRotation =
            Quaternion.LookRotation(directionToEnemy);

        Quaternion enemyTargetRotation =
            Quaternion.LookRotation(-directionToEnemy);

        Quaternion playerStart = playerTurnTarget.rotation;
        Quaternion enemyStart = enemyRoot.rotation;

        float elapsed = 0f;

        while (elapsed < rotationDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / rotationDuration);
            float smoothT = t * t * (3f - 2f * t);

            if (playerTurnTarget != null)
                playerTurnTarget.rotation = Quaternion.Slerp(
                    playerStart, playerTargetRotation, smoothT);

            if (enemyRoot != null)
                enemyRoot.rotation = Quaternion.Slerp(
                    enemyStart, enemyTargetRotation, smoothT);

            yield return null;
        }

        if (playerTurnTarget != null)
            playerTurnTarget.rotation = playerTargetRotation;

        if (enemyRoot != null)
            enemyRoot.rotation = enemyTargetRotation;
    }

    // --------------------------------------------------
    // PLAYER ATTACK
    // --------------------------------------------------

    public IEnumerator PlayPlayerAttack()
    {
        if (playerRoot == null || enemyRoot == null)
            yield break;

        Vector3 playerStart = playerRoot.position;

        Vector3 direction =
            enemyRoot.position - playerRoot.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            direction = playerRoot.forward;

        direction.Normalize();

        float availableDistance =
            Vector3.Distance(playerRoot.position, enemyRoot.position)
            - minimumAttackDistance;

        float distance =
            Mathf.Min(playerLungeDistance, Mathf.Max(0f, availableDistance));

        Vector3 lungeOffset = direction * distance;

        yield return MovePlayerBy(lungeOffset, lungeDuration);

        Vector3 enemyEffectPosition =
            enemyRoot.position + Vector3.up;

        SpawnEffect(
            playerAttackEffect,
            enemyEffectPosition - direction * 0.35f,
            direction);

        SpawnEffect(
            impactEffect,
            enemyEffectPosition,
            -direction);

        yield return new WaitForSeconds(0.12f);

        yield return MovePlayerTo(playerStart, returnDuration);
    }

    // --------------------------------------------------
    // ENEMY ATTACK / PLAYER DEFENSE
    // --------------------------------------------------

    public IEnumerator PlayEnemyAttack(bool playerIsDefending)
    {
        if (playerRoot == null || enemyRoot == null)
            yield break;

        Vector3 playerStart = playerRoot.position;
        Vector3 enemyStart = enemyRoot.position;

        Vector3 directionToPlayer =
            playerRoot.position - enemyRoot.position;

        directionToPlayer.y = 0f;

        if (directionToPlayer.sqrMagnitude < 0.0001f)
            directionToPlayer = enemyRoot.forward;

        directionToPlayer.Normalize();

        if (playerIsDefending)
        {
            Vector3 playerEffectPosition =
                playerRoot.position + Vector3.up;

            SpawnEffect(
                shieldEffect,
                playerEffectPosition,
                directionToPlayer);

            Vector3 sideways =
                Vector3.Cross(Vector3.up, directionToPlayer).normalized;

            Vector3 sidestep =
                -directionToPlayer * backwardStepDistance +
                sideways * sidestepDistance;

            yield return MovePlayerBy(
                sidestep,
                sidestepDuration);
        }

        // Recalculate direction after the player's sidestep.
        directionToPlayer =
            playerRoot.position - enemyRoot.position;

        directionToPlayer.y = 0f;

        if (directionToPlayer.sqrMagnitude < 0.0001f)
            directionToPlayer = enemyRoot.forward;

        directionToPlayer.Normalize();

        float availableDistance =
            Vector3.Distance(enemyRoot.position, playerRoot.position)
            - minimumAttackDistance;

        float distance =
            Mathf.Min(enemyLungeDistance, Mathf.Max(0f, availableDistance));

        Vector3 enemyTarget =
            enemyRoot.position + directionToPlayer * distance;

        yield return MoveEnemyTo(enemyTarget, lungeDuration);

        Vector3 impactPosition =
            playerRoot.position + Vector3.up;

        SpawnEffect(
            enemyAttackEffect,
            impactPosition - directionToPlayer * 0.35f,
            directionToPlayer);

        SpawnEffect(
            impactEffect,
            impactPosition,
            -directionToPlayer);

        yield return new WaitForSeconds(0.12f);

        yield return MoveEnemyTo(enemyStart, returnDuration);

        if (playerIsDefending)
            yield return MovePlayerTo(playerStart, returnDuration);
    }

    // --------------------------------------------------
    // PLAYER CHARACTER CONTROLLER MOVEMENT
    // --------------------------------------------------

    private IEnumerator MovePlayerBy(
        Vector3 displacement,
        float duration)
    {
        if (playerRoot == null)
            yield break;

        Vector3 targetPosition =
            playerRoot.position + displacement;

        yield return MovePlayerTo(targetPosition, duration);
    }

    private IEnumerator MovePlayerTo(
        Vector3 targetPosition,
        float duration)
    {
        if (playerRoot == null)
            yield break;

        Vector3 startPosition = playerRoot.position;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = t * t * (3f - 2f * t);

            Vector3 nextPosition =
                Vector3.Lerp(startPosition, targetPosition, smoothT);

            Vector3 movement = nextPosition - playerRoot.position;

            if (playerCharacterController != null &&
                playerCharacterController.enabled)
            {
                playerCharacterController.Move(movement);
            }
            else
            {
                playerRoot.position = nextPosition;
            }

            yield return null;
        }

        Vector3 remainingMovement =
            targetPosition - playerRoot.position;

        if (playerCharacterController != null &&
            playerCharacterController.enabled)
        {
            playerCharacterController.Move(remainingMovement);
        }
        else
        {
            playerRoot.position = targetPosition;
        }
    }

    // --------------------------------------------------
    // ENEMY MOVEMENT
    // --------------------------------------------------

    private IEnumerator MoveEnemyTo(
        Vector3 targetPosition,
        float duration)
    {
        if (enemyRoot == null)
            yield break;

        Vector3 startPosition = enemyRoot.position;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = t * t * (3f - 2f * t);

            enemyRoot.position =
                Vector3.Lerp(startPosition, targetPosition, smoothT);

            yield return null;
        }

        if (enemyRoot != null)
            enemyRoot.position = targetPosition;
    }

    // --------------------------------------------------
    // VFX
    // --------------------------------------------------

    private void SpawnEffect(
        GameObject prefab,
        Vector3 position,
        Vector3 direction)
    {
        if (prefab == null)
            return;

        Quaternion rotation = Quaternion.identity;

        if (direction.sqrMagnitude > 0.0001f)
            rotation = Quaternion.LookRotation(direction.normalized);

        GameObject effect = Instantiate(
            prefab,
            position,
            rotation);

        ParticleSystem[] particles =
            effect.GetComponentsInChildren<ParticleSystem>(true);

        float longestLifetime = 0f;

        foreach (ParticleSystem particle in particles)
        {
            particle.Play(true);

            var main = particle.main;

            float lifetime = main.startLifetime.constantMax +
                             main.duration;

            longestLifetime = Mathf.Max(
                longestLifetime,
                lifetime);
        }

        Destroy(effect, Mathf.Max(3f, longestLifetime + 0.5f));
    }

    // --------------------------------------------------
    // EXIT COMBAT
    // --------------------------------------------------

    public void ExitCombat()
    {
        if (!presentationActive)
            return;

        if (playerTurnTarget != null)
            playerTurnTarget.rotation = originalPlayerRotation;

        if (enemyRoot != null)
            enemyRoot.rotation = originalEnemyRotation;

        if (combatTargetGroup != null)
            combatTargetGroup.Targets.Clear();

        if (explorationCamera != null)
            explorationCamera.Priority.Value = originalExplorationPriority;

        if (combatCamera != null)
            combatCamera.Priority.Value = originalCombatPriority;

        if (explorationCameraInput != null)
            explorationCameraInput.enabled = true;

        playerRoot = null;
        playerTurnTarget = null;
        enemyRoot = null;
        playerCharacterController = null;

        presentationActive = false;
    }
}