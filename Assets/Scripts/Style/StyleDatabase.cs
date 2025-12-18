using UnityEngine;

[CreateAssetMenu(fileName = "StyleDatabase", menuName = "Game/Style Database")]
public class StyleDatabase : ScriptableObject
{
    public StyleEntryData[] entries;

    public StyleEntryData GetById(int id)
    {
        foreach (var entry in entries)
        {
            if (entry.id == id)
                return entry;
        }
        return null;
    }
}
