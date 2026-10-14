using UnityEngine;

[CreateAssetMenu(fileName = "NewDiaryEntry", menuName = "Diary/Diary Entry")]
public class DiaryEntry : ScriptableObject
{
    [Header("Content")]
    public string header;

    [TextArea(5, 12)]
    public string content;

    public string GetFormattedText()
    {
        return $"<b>{header}</b>\n\n{content}";
    }
}