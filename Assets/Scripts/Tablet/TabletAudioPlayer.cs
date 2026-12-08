using UnityEngine;

/// <summary>
/// When a tablet piece is collected and it has a narration clip, opens the tablet viewer
/// (the world freezes, the narration plays, the player can skip).
/// Tablets without narration audio do nothing here.
/// </summary>
public class TabletAudioPlayer : MonoBehaviour
{
    [SerializeField] private TabletTracker tracker;
    [SerializeField] private MiniGameHost host;

    private void OnEnable()
    {
        if (tracker != null) tracker.TabletCollected += OnCollected;
    }

    private void OnDisable()
    {
        if (tracker != null) tracker.TabletCollected -= OnCollected;
    }

    private void OnCollected(TabletDefinition tablet)
    {
        if (host == null || tablet == null || tablet.DescriptionAudio == null) return;

        host.StartTabletView(tablet, null);
    }
}