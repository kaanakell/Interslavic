using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Shows a collected tablet (icon, name, description) and plays its narration.
/// Closes by itself when the narration ends, or earlier with the Skip button / skip key.
/// Opened through MiniGameHost.StartTabletView so the world is frozen while it is up.
/// "root" must be a CHILD object (this component hides it in Awake).
/// </summary>
public class TabletViewerUI : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private TMP_Text descriptionLabel;
    [SerializeField] private Image iconImage;
    [SerializeField] private Button skipButton;
    [Tooltip("Optional: a key/button that also skips (assign your Interact action).")]
    [SerializeField] private InputActionReference skipAction;
    [Tooltip("A 2D AudioSource (Spatial Blend = 0), Play On Awake off.")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [Tooltip("Extra pause after the narration ends before the viewer closes.")]
    [SerializeField, Min(0f)] private float endPadding = 0.6f;

    private Action<bool> onFinished;
    private bool open;
    private float startTime;
    private float duration;
    private int openedFrame = -1;

    private void Awake()
    {
        if (root != null) root.SetActive(false);
        if (skipButton != null) skipButton.onClick.AddListener(Close);
    }

    public void Open(TabletDefinition tablet, Action<bool> finished)
    {
        onFinished = finished;
        open = true;
        openedFrame = Time.frameCount; // ignore the key press that picked the tablet up
        startTime = Time.unscaledTime;

        if (titleLabel != null) titleLabel.text = tablet.DisplayName;
        if (descriptionLabel != null) descriptionLabel.text = tablet.Description;

        if (iconImage != null)
        {
            iconImage.gameObject.SetActive(tablet.Icon != null);
            iconImage.sprite = tablet.Icon;
        }

        AudioClip clip = tablet.DescriptionAudio;
        duration = clip != null ? clip.length : 0f;

        if (skipAction != null) skipAction.action.Enable();
        if (root != null) root.SetActive(true);

        if (audioSource != null && clip != null)
        {
            audioSource.Stop();
            audioSource.clip = clip;
            audioSource.volume = volume;
            audioSource.Play(); // audio keeps playing while Time.timeScale = 0
        }
    }

    private void Update()
    {
        if (!open || Time.frameCount == openedFrame) return;

        if (skipAction != null && skipAction.action.WasPressedThisFrame())
        {
            Close();
            return;
        }

        // Unscaled time, because the game is paused (timeScale 0) while this is open.
        if (Time.unscaledTime - startTime >= duration + endPadding)
            Close();
    }

    private void Close()
    {
        if (!open) return;
        open = false;

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = null;
        }

        if (root != null) root.SetActive(false);

        Action<bool> callback = onFinished;
        onFinished = null;
        callback?.Invoke(true);
    }

    private void OnDisable()
    {
        if (audioSource != null) audioSource.Stop();
    }
}
