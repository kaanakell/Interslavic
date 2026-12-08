using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// On-screen quest indicator: objective text, "1/3" counter, one icon slot per tablet piece, and a short
/// "piece found" toast. Hidden until the quest is accepted, and hidden while a mini game or dialogue is open.
/// "root" must be a child object (same rule as InteractionPromptUI).
/// </summary>
public class QuestHUD : MonoBehaviour
{
    [Serializable]
    public class Slot
    {
        public TabletDefinition tablet;
        public Image image;
    }

    [Header("References")]
    [SerializeField] private QuestGiver quest;
    [SerializeField] private TabletTracker tracker;
    [SerializeField] private MiniGameHost host;
    [SerializeField] private CombatManager combat;
    [SerializeField] private GameObject root;

    [Header("Labels")]
    [SerializeField] private TMP_Text objectiveLabel;
    [SerializeField] private TMP_Text counterLabel;
    [SerializeField] private TMP_Text toastLabel;

    [Header("Slots (one per tablet piece)")]
    [SerializeField] private Slot[] slots;
    [SerializeField] private Color missingColor = new Color(0f, 0f, 0f, 0.45f);
    [SerializeField] private Color collectedColor = Color.white;

    [Header("Texts")]
    [SerializeField] private string findText = "Find the pieces of the Baška tablet";
    [SerializeField] private string returnText = "Bring the pieces to {0}";
    [SerializeField] private string doneText = "The Baška tablet is whole again!";
    [SerializeField] private string toastFormat = "Tablet piece found: {0}";
    [SerializeField, Min(0.5f)] private float toastSeconds = 2.5f;

    private Coroutine toastRoutine;

    private void OnEnable()
    {
        if (tracker != null) tracker.TabletCollected += OnCollected;

        if (quest != null)
        {
            quest.Accepted += Refresh;
            quest.TabletDelivered += OnDelivered;
            quest.Completed += Refresh;
        }

        if (toastLabel != null) toastLabel.gameObject.SetActive(false);
        Refresh();
    }

    private void OnDisable()
    {
        if (tracker != null) tracker.TabletCollected -= OnCollected;

        if (quest != null)
        {
            quest.Accepted -= Refresh;
            quest.TabletDelivered -= OnDelivered;
            quest.Completed -= Refresh;
        }
    }

    // Update still runs while Time.timeScale is 0, so this reacts the moment a mini game opens or closes.
    private void Update()
    {
        UpdateVisibility();
    }

    private void UpdateVisibility()
    {
        if (root == null) return;

        bool visible = (quest == null || quest.IsAccepted) &&
                       (host == null || !host.IsOpen) &&
                       (combat == null || !combat.IsCombatActive);

        if (root.activeSelf != visible)
            root.SetActive(visible);
    }

    private void OnDelivered(TabletDefinition _) => Refresh();

    private void OnCollected(TabletDefinition tablet)
    {
        Refresh();

        Slot slot = FindSlot(tablet);
        if (slot != null && slot.image != null && isActiveAndEnabled)
            StartCoroutine(Punch(slot.image.rectTransform));

        if (toastLabel != null && isActiveAndEnabled)
        {
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(Toast(string.Format(toastFormat, tablet.DisplayName)));
        }
    }

    private void Refresh()
    {
        UpdateVisibility();
        if (tracker == null) return;

        foreach (Slot slot in slots)
        {
            if (slot.image == null) continue;

            if (slot.tablet != null && slot.tablet.Icon != null)
                slot.image.sprite = slot.tablet.Icon;

            slot.image.color = tracker.Has(slot.tablet) ? collectedColor : missingColor;
        }

        if (counterLabel != null)
            counterLabel.text = $"{tracker.Count}/{tracker.Total}";

        if (objectiveLabel != null)
        {
            if (quest != null && quest.IsCompleted) objectiveLabel.text = doneText;
            else if (tracker.AllCollected && quest != null) objectiveLabel.text = string.Format(returnText, quest.NpcName);
            else objectiveLabel.text = findText;
        }
    }

    private Slot FindSlot(TabletDefinition tablet)
    {
        foreach (Slot s in slots)
            if (s.tablet == tablet) return s;
        return null;
    }

    private IEnumerator Punch(RectTransform rect)
    {
        const float duration = 0.4f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(elapsed / duration);
            rect.localScale = Vector3.one * (1f + 0.4f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }

        rect.localScale = Vector3.one;
    }

    private IEnumerator Toast(string message)
    {
        toastLabel.text = message;
        toastLabel.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(toastSeconds);
        toastLabel.gameObject.SetActive(false);
        toastRoutine = null;
    }
}