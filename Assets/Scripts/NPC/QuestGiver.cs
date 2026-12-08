using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The NPC who gives the main quest and takes the tablet pieces.
/// - On scene start (optional) it opens the intro dialogue; finishing it accepts the quest.
/// - Talking to it later: if the player owns a piece that was not handed in yet, that piece's dialogue plays
///   (the NPC "tells more with each piece"); otherwise the reminder plays.
/// - After the last piece: completedDialogue, then Completed fires (use it to rebuild the tablet / open the finale).
/// </summary>
public class QuestGiver : MonoBehaviour, IInteractable
{
    [Serializable]
    public class TurnIn
    {
        public TabletDefinition tablet;
        public DialogueData dialogue;
    }

    [Header("References")]
    [SerializeField] private MiniGameHost host;
    [SerializeField] private TabletTracker tracker;

    [Header("Identity")]
    [SerializeField] private string npcName = "Quest giver";
    [SerializeField] private string talkPrompt = "Talk";
    [SerializeField] private string handOverPrompt = "Give tablet piece";

    [Header("Dialogue")]
    [SerializeField] private bool startDialogueOnSceneLoad = true;
    [SerializeField] private DialogueData introDialogue;
    [SerializeField] private DialogueData reminderDialogue;
    [SerializeField] private DialogueData completedDialogue;
    [SerializeField] private DialogueData afterQuestDialogue;

    [Tooltip("One entry per tablet piece, in the order you want them told.")]
    [SerializeField] private List<TurnIn> turnIns = new List<TurnIn>();

    private readonly HashSet<TabletDefinition> delivered = new HashSet<TabletDefinition>();

    public event Action Accepted;
    public event Action<TabletDefinition> TabletDelivered;
    public event Action Completed;

    public bool IsAccepted { get; private set; }
    public bool IsCompleted { get; private set; }
    public string NpcName => npcName;

    public string Prompt => IsAccepted && NextTurnIn() != null ? handOverPrompt : talkPrompt;
    public bool CanInteract => host != null && !host.IsOpen;

    private IEnumerator Start()
    {
        if (!startDialogueOnSceneLoad) yield break;

        // One frame so every other Awake/OnEnable (player, interactor, UI) has run before we freeze things.
        yield return null;
        if (!IsAccepted) Interact(null);
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (host == null || host.IsOpen) return;

        if (!IsAccepted)
        {
            Talk(introDialogue, Accept);
            return;
        }

        TurnIn next = NextTurnIn();
        if (next != null)
        {
            Talk(next.dialogue, () => Deliver(next));
            return;
        }

        Talk(IsCompleted ? afterQuestDialogue : reminderDialogue, null);
    }

    private TurnIn NextTurnIn()
    {
        foreach (TurnIn t in turnIns)
            if (t.tablet != null && !delivered.Contains(t.tablet) && tracker != null && tracker.Has(t.tablet))
                return t;
        return null;
    }

    private void Accept()
    {
        IsAccepted = true;
        Accepted?.Invoke();
    }

    private void Deliver(TurnIn turnIn)
    {
        delivered.Add(turnIn.tablet);
        TabletDelivered?.Invoke(turnIn.tablet);

        if (delivered.Count >= turnIns.Count)
            Talk(completedDialogue, Complete);
    }

    private void Complete()
    {
        IsCompleted = true;
        Completed?.Invoke();
    }

    /// <summary>Plays a dialogue, then runs onDone. A missing/empty dialogue just runs onDone right away.</summary>
    private void Talk(DialogueData dialogue, Action onDone)
    {
        if (dialogue == null || dialogue.Lines.Count == 0)
        {
            onDone?.Invoke();
            return;
        }

        host.StartDialogue(dialogue, _ => onDone?.Invoke());
    }
}
