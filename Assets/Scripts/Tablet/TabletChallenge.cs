using UnityEngine;

/// <summary>
/// An NPC / object that gives the player a mini game (quiz or rhythm). Passing it reveals a tablet piece.
/// Failing just lets the player try again. Works with anything that has a collider on the Interactable layer.
/// </summary>
public class TabletChallenge : MonoBehaviour, IInteractable
{
    public enum Kind { Quiz, Rhythm }

    [Header("References")]
    [SerializeField] private MiniGameHost host;
    [SerializeField] private TabletReveal reward;
    [Tooltip("Optional: the challenge only becomes available once the quest was accepted.")]
    [SerializeField] private QuestGiver questGiver;

    [Header("Challenge")]
    [SerializeField] private Kind kind = Kind.Quiz;
    [SerializeField] private QuizData quiz;
    [SerializeField] private RhythmChartData rhythmChart;
    [SerializeField] private string prompt = "Talk";

    [Header("Optional dialogue")]
    [Tooltip("Played once before the first attempt.")]
    [SerializeField] private DialogueData introDialogue;
    [Tooltip("Played after passing, right before the tablet appears.")]
    [SerializeField] private DialogueData successDialogue;

    private bool introSeen;
    private bool completed;

    public string Prompt => prompt;

    public bool CanInteract =>
        !completed && host != null && !host.IsOpen &&
        (questGiver == null || questGiver.IsAccepted);

    public void Interact(PlayerInteractor interactor)
    {
        if (!CanInteract) return;

        if (!introSeen && introDialogue != null)
        {
            host.StartDialogue(introDialogue, _ =>
            {
                introSeen = true;
                StartChallenge();
            });
            return;
        }

        StartChallenge();
    }

    private void StartChallenge()
    {
        if (kind == Kind.Quiz) host.StartQuiz(quiz, OnFinished);
        else host.StartRhythm(rhythmChart, OnFinished);
    }

    private void OnFinished(bool passed)
    {
        if (!passed) return; // try again by interacting once more

        completed = true;

        if (successDialogue != null)
            host.StartDialogue(successDialogue, _ => Reward());
        else
            Reward();
    }

    private void Reward()
    {
        if (reward != null) reward.Reveal();
    }
}
