using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Dialogue box overlay. Opened through MiniGameHost.StartDialogue so the world is frozen while it is up.
/// "root" must be a CHILD object (this component hides it in Awake; hiding its own GameObject would disable the script).
/// Advance with the button or the optional action (assign your Interact action). First press finishes the typing, second goes on.
/// </summary>
public class DialogueUI : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text speakerLabel;
    [SerializeField] private TMP_Text bodyLabel;
    [SerializeField] private TMP_Text translationLabel;
    [SerializeField] private Button continueButton;
    [SerializeField] private InputActionReference advanceAction;
    [SerializeField] private bool showTranslation = true;
    [SerializeField, Min(0f)] private float charsPerSecond = 45f; // 0 = instant

    [Tooltip("Optional. A 2D AudioSource (Spatial Blend 0, Play On Awake off) for voice lines.")]
    [SerializeField] private AudioSource voiceSource;

    private DialogueData data;
    private Action<bool> onFinished;
    private int index;
    private Coroutine typing;
    private int openedFrame = -1;

    private void Awake()
    {
        if (root != null) root.SetActive(false);
        if (continueButton != null) continueButton.onClick.AddListener(Advance);
    }

    public void Open(DialogueData dialogue, Action<bool> finished)
    {
        data = dialogue;
        onFinished = finished;
        index = 0;
        openedFrame = Time.frameCount; // ignore the key press that opened us (usually the same Interact key)

        if (advanceAction != null) advanceAction.action.Enable();
        if (root != null) root.SetActive(true);

        ShowLine();
    }

    private void Update()
    {
        if (data == null || Time.frameCount == openedFrame) return;

        if (advanceAction != null && advanceAction.action.WasPressedThisFrame())
            Advance();
    }

    private void Advance()
    {
        if (data == null || Time.frameCount == openedFrame) return;

        if (typing != null)
        {
            // Finish the current line instantly.
            StopCoroutine(typing);
            typing = null;
            bodyLabel.maxVisibleCharacters = int.MaxValue;
            return;
        }

        index++;
        if (index >= data.Lines.Count) Close();
        else ShowLine();
    }

    private void ShowLine()
    {
        DialogueLine line = data.Lines[index];

        PlayVoice(line.voice); // a line without a voice clip also cuts off the previous one

        if (speakerLabel != null) speakerLabel.text = line.speaker;

        if (translationLabel != null)
        {
            translationLabel.gameObject.SetActive(showTranslation && !string.IsNullOrEmpty(line.translation));
            translationLabel.text = line.translation;
        }

        bodyLabel.text = line.text;

        if (charsPerSecond <= 0f)
        {
            bodyLabel.maxVisibleCharacters = int.MaxValue;
            return;
        }

        bodyLabel.maxVisibleCharacters = 0;
        typing = StartCoroutine(Type());
    }

    private IEnumerator Type()
    {
        bodyLabel.ForceMeshUpdate();
        int total = bodyLabel.textInfo.characterCount;
        float shown = 0f;

        while (shown < total)
        {
            shown += charsPerSecond * Time.unscaledDeltaTime; // game is paused (timeScale 0) while talking
            bodyLabel.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
            yield return null;
        }

        bodyLabel.maxVisibleCharacters = int.MaxValue;
        typing = null;
    }

    private void PlayVoice(AudioClip clip)
    {
        if (voiceSource == null) return;

        voiceSource.Stop();
        if (clip == null) return;

        voiceSource.clip = clip;
        voiceSource.Play(); // audio keeps playing while Time.timeScale = 0
    }

    private void StopVoice()
    {
        if (voiceSource == null) return;
        voiceSource.Stop();
        voiceSource.clip = null;
    }

    private void OnDisable() => StopVoice();

    private void Close()
    {
        StopVoice();
        if (root != null) root.SetActive(false);

        Action<bool> callback = onFinished;
        data = null;
        onFinished = null;
        typing = null;

        callback?.Invoke(true);
    }
}