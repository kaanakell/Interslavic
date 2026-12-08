using UnityEngine;

/// <summary>
/// Plays a "yes" sound for a right answer and a "no" sound for a wrong one.
/// The quiz UI calls Play(correct) right after the player checks an answer.
/// Audio is not affected by Time.timeScale = 0, so this works while the quiz has the game paused.
/// </summary>
public class QuizAudioFeedback : MonoBehaviour
{
    [Tooltip("A 2D AudioSource (Spatial Blend = 0), Play On Awake off.")]
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip correctClip;
    [SerializeField] private AudioClip wrongClip;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    public void Play(bool correct)
    {
        AudioClip clip = correct ? correctClip : wrongClip;
        if (source == null || clip == null) return;

        source.PlayOneShot(clip, volume);
    }
}
