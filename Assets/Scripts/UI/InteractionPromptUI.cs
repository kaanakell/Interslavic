
using TMPro;
using UnityEngine;

public class InteractionPromptUI : MonoBehaviour
{
    [SerializeField] private PlayerInteractor interactor;
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text label;
    [SerializeField] private string keyHint = "E";

    private void OnEnable()
    {
        if (interactor == null) return;

        interactor.FocusChanged += OnFocusChanged;
        OnFocusChanged(interactor.Current);
    }

    private void OnDisable()
    {
        if (interactor != null)
            interactor.FocusChanged -= OnFocusChanged;

        // Always hide the prompt when this component is disabled.
        if (root != null && root != gameObject)
            root.SetActive(false);
    }

    private void OnFocusChanged(IInteractable focus)
    {
        if (root == null) return;

        bool show = focus != null;
        root.SetActive(show);

        if (show && label != null)
            label.text = $"[{keyHint}] {focus.Prompt}";
    }
}
