using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DialogueLine
{
    public string speaker;

    [Tooltip("Main text shown (e.g. the Interslavic version).")]
    [TextArea(2, 6)] public string text;

    [Tooltip("Optional smaller subtitle (e.g. the English version).")]
    [TextArea(2, 6)] public string translation;

    [Tooltip("Optional voice line, played when this line appears.")]
    public AudioClip voice;
}

/// <summary>
/// A short conversation. Create via Assets > Create > Interslavic > Dialogue.
/// </summary>
[CreateAssetMenu(menuName = "Interslavic/Dialogue", fileName = "NewDialogue")]
public class DialogueData : ScriptableObject
{
    [SerializeField] private List<DialogueLine> lines = new List<DialogueLine>();

    public IReadOnlyList<DialogueLine> Lines => lines;
}