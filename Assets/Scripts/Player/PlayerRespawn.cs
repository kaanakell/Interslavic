using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Puts the player back on a safe spot from a moment ago.
/// Triggers: RespawnTrigger volumes (water, out of bounds), a kill height, or holding the Unstuck button.
/// Put this on the Player root (next to PlayerController and CharacterController).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerRespawn : MonoBehaviour
{
    private struct Record
    {
        public Vector3 position;
        public float time;
    }

    [Header("References")]
    [SerializeField] private PlayerController player;
    [SerializeField] private MiniGameHost host;        // optional: no respawn while a mini game/dialogue is open
    [SerializeField] private CombatManager combat;     // optional: no respawn during combat
    [Tooltip("Cameras that follow the player, so they jump with the player instead of swooping across the map.")]
    [SerializeField] private CinemachineCamera[] camerasToWarp;

    [Header("Safe position history")]
    [SerializeField, Min(0.05f)] private float recordInterval = 0.25f;
    [Tooltip("On respawn the player goes back to where they were about this many seconds ago.")]
    [SerializeField, Min(0f)] private float rewindSeconds = 1.5f;
    [SerializeField, Min(2)] private int historySize = 24;

    [Header("Out of bounds")]
    [SerializeField] private bool useKillHeight = true;
    [SerializeField] private float killHeight = -10f;

    [Header("Manual unstuck")]
    [Tooltip("Add an 'Unstuck' button action to your Input Actions asset and assign it here (optional).")]
    [SerializeField] private InputActionReference unstuckAction;
    [SerializeField, Min(0.1f)] private float holdSeconds = 1f;

    private CharacterController controller;
    private readonly List<Record> history = new List<Record>();
    private float recordTimer;
    private float heldTime;

    private bool IsBusy =>
        (host != null && host.IsOpen) ||
        (combat != null && combat.IsCombatActive);

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (player == null) player = GetComponent<PlayerController>();
    }

    private void OnEnable()
    {
        if (unstuckAction != null) unstuckAction.action.Enable();
    }

    private void Start()
    {
        AddRecord(transform.position); // so there is always somewhere to go back to
    }

    private void Update()
    {
        if (IsBusy)
        {
            heldTime = 0f;
            return;
        }

        // 1) Remember safe spots: only while standing on the ground.
        recordTimer += Time.deltaTime;
        if (recordTimer >= recordInterval && controller.isGrounded)
        {
            recordTimer = 0f;
            AddRecord(transform.position);
        }

        // 2) Fell out of the world.
        if (useKillHeight && transform.position.y < killHeight)
        {
            RespawnToSafe();
            return;
        }

        // 3) Manual: hold the button.
        if (unstuckAction != null && unstuckAction.action.IsPressed())
        {
            heldTime += Time.deltaTime;
            if (heldTime >= holdSeconds)
            {
                heldTime = 0f;
                RespawnToSafe();
            }
        }
        else
        {
            heldTime = 0f;
        }
    }

    /// <summary>0..1 progress of the held unstuck button, handy for a small UI ring.</summary>
    public float UnstuckProgress => unstuckAction == null ? 0f : Mathf.Clamp01(heldTime / holdSeconds);

    public bool RespawnToSafe()
    {
        if (history.Count == 0 || IsBusy) return false;

        Vector3 target = PickSafePosition() + Vector3.up * 0.05f;
        Vector3 delta = target - transform.position;

        // A CharacterController overrides transform.position every Move unless it is off while teleporting.
        controller.enabled = false;
        transform.position = target;
        controller.enabled = true;
        Physics.SyncTransforms();

        if (player != null) player.ResetMotion();

        foreach (CinemachineCamera cam in camerasToWarp)
            if (cam != null && cam.Follow != null)
                cam.OnTargetObjectWarped(cam.Follow, delta);

        // Forget everything newer than where we are now, so a second hazard can't send us back into the same trap.
        history.Clear();
        AddRecord(target);
        recordTimer = 0f;
        return true;
    }

    private Vector3 PickSafePosition()
    {
        // Newest record that is at least rewindSeconds old; if none is old enough, the oldest one.
        for (int i = history.Count - 1; i >= 0; i--)
            if (Time.time - history[i].time >= rewindSeconds)
                return history[i].position;

        return history[0].position;
    }

    private void AddRecord(Vector3 position)
    {
        history.Add(new Record { position = position, time = Time.time });
        if (history.Count > historySize) history.RemoveAt(0);
    }
}
