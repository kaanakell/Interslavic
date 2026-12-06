[System.Serializable]
public class CombatWordOption
{
    public string Word;
    public string EnglishMeaning;
    public bool IsCorrect;

    public CombatWordOption(
        string word,
        string englishMeaning,
        bool isCorrect)
    {
        Word = word;
        EnglishMeaning = englishMeaning;
        IsCorrect = isCorrect;
    }
}