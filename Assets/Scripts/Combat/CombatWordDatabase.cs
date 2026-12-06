
using System.Collections.Generic;
using UnityEngine;

public class CombatWordDatabase : MonoBehaviour
{
    [Header("Attack Words")]
    [SerializeField]
    private string[] attackWords =
    {
        "meč",
        "udariti",
        "napad",
        "boj",
        "oružje",
        "bodnuti",
        "vojna",
        "pobiti",
        "bojevati",
        "bojka",
        "sporiti",
        "bojevnik"
    };

    [SerializeField]
    private string[] attackDistractors =
    {
        "kot",
        "govedo",
        "kategorija",
        "skotnik",
        "voz",
        "karp",
        "karies",
        "koryto",
        "ležišče",
        "postelj",
        "vozglavje",
        "prostrina"
    };

    [Header("Defense Words")]
    [SerializeField]
    private string[] defenseWords =
    {
        "obrana",
        "zaščita",
        "ščit",
        "zaslanjati",
        "bezpečny",
        "ohrana",
        "izběgti",
        "krčati sę",
        "podcěnjati",
        "obstanoviti"
    };

    [SerializeField]
    private string[] defenseDistractors =
    {
        "ograda",
        "drěn",
        "mašina",
        "kniga",
        "jabloko",
        "jelo",
        "čuvstvo",
        "zub",
        "kol",
        "žaba"
    };


    private string TranslateWord(string word)
    {
        switch (word)
        {
            // Attack words
            case "meč": return "sword";
            case "udariti": return "to strike / hit";
            case "napad": return "attack";
            case "boj": return "battle / fight";
            case "oružje": return "weapon";
            case "bodnuti": return "to stab";
            case "vojna": return "war";
            case "pobiti": return "to kill";
            case "bojevati": return "to fight";
            case "bojka": return "fight / combat";
            case "sporiti": return "to dispute / argue";
            case "bojevnik": return "warrior";

            // Attack distractors
            case "kot": return "angle / corner";
            case "govedo": return "cattle";
            case "kategorija": return "category";
            case "skotnik": return "livestock";
            case "voz": return "cart / wagon";
            case "karp": return "carp";
            case "karies": return "tooth decay";
            case "koryto": return "trough";
            case "ležišče": return "bed / sleeping place";
            case "postelj": return "bed";
            case "vozglavje": return "headboard";
            case "prostrina": return "open space";

            // Defense words
            case "obrana": return "defense";
            case "zaščita": return "protection";
            case "ščit": return "shield";
            case "zaslanjati": return "to shield / cover";
            case "bezpečny": return "safe / secure";
            case "ohrana": return "protection / security";
            case "izběgti": return "to avoid / escape";
            case "krčati sę": return "to crouch";
            case "podcěnjati": return "to underestimate";
            case "obstanoviti": return "to stop";

            // Defense distractors
            case "ograda": return "fence";
            case "drěn": return "dogwood";
            case "mašina": return "machine";
            case "kniga": return "book";
            case "jabloko": return "apple";
            case "jelo": return "food";
            case "čuvstvo": return "feeling";
            case "zub": return "tooth";
            case "kol": return "stake / pole";
            case "žaba": return "frog";

            default: return "translation unavailable";
        }
    }


    public List<CombatWordOption> GetAttackOptions()
    {
        return GenerateOptions(attackWords, attackDistractors);
    }

    public List<CombatWordOption> GetDefenseOptions()
    {
        return GenerateOptions(defenseWords, defenseDistractors);
    }

    private List<CombatWordOption> GenerateOptions(
        string[] correctWords,
        string[] incorrectWords)
    {
        List<CombatWordOption> options =
            new List<CombatWordOption>();

        if (correctWords == null || correctWords.Length < 2 ||
            incorrectWords == null || incorrectWords.Length < 2)
        {
            Debug.LogError(
                "CombatWordDatabase requires at least two correct " +
                "and two incorrect words for each category.");

            return options;
        }

        List<string> correctPool =
            new List<string>(correctWords);

        List<string> incorrectPool =
            new List<string>(incorrectWords);

        // Select two correct answers.
        for (int i = 0; i < 2; i++)
        {
            int index = Random.Range(0, correctPool.Count);

            options.Add(new CombatWordOption(
                correctPool[index],
                TranslateWord(correctPool[index]),
                true));

            correctPool.RemoveAt(index);
        }

        // Select two distractors.
        for (int i = 0; i < 2; i++)
        {
            int index = Random.Range(0, incorrectPool.Count);

            options.Add(new CombatWordOption(
                incorrectPool[index],
                TranslateWord(incorrectPool[index]),
                false));

            incorrectPool.RemoveAt(index);
        }

        // Shuffle all four options.
        for (int i = 0; i < options.Count; i++)
        {
            int randomIndex = Random.Range(i, options.Count);

            CombatWordOption temp = options[i];
            options[i] = options[randomIndex];
            options[randomIndex] = temp;
        }

        return options;
    }
}
