using System.Collections;
using UnityEngine;

/// <summary>
/// Hides a tablet piece (the child object that has the model + TabletPickup) until its challenge is done,
/// then makes it appear with a small rise-and-scale animation.
/// Put this on an ACTIVE parent object; "pickup" is the child that gets hidden/shown.
/// </summary>
public class TabletReveal : MonoBehaviour
{
    [SerializeField] private GameObject pickup;
    [SerializeField] private GameObject revealEffectPrefab; // optional particles/sparkle
    [SerializeField] private float riseHeight = 0.3f;
    [SerializeField, Min(0.05f)] private float duration = 0.8f;

    public bool IsRevealed { get; private set; }

    private void Awake()
    {
        if (pickup != null) pickup.SetActive(false);
    }

    public void Reveal()
    {
        if (IsRevealed || pickup == null) return;
        IsRevealed = true;

        pickup.SetActive(true);

        if (revealEffectPrefab != null)
            Destroy(Instantiate(revealEffectPrefab, pickup.transform.position, Quaternion.identity), 5f);

        StartCoroutine(Animate());
    }

    private IEnumerator Animate()
    {
        Transform t = pickup.transform;
        Vector3 endPos = t.localPosition;
        Vector3 endScale = t.localScale;
        Vector3 startPos = endPos - Vector3.up * riseHeight;

        t.localPosition = startPos;
        t.localScale = Vector3.zero;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float k = Mathf.Clamp01(elapsed / duration);
            float s = 1f - Mathf.Pow(1f - k, 3f); // ease out

            t.localPosition = Vector3.Lerp(startPos, endPos, s);
            t.localScale = endScale * s;
            yield return null;
        }

        t.localPosition = endPos;
        t.localScale = endScale;
    }
}
