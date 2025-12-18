using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class PlayerMatchStats
{
    public string playerName;
    public int kills;
    public int deaths;
    public int killStreak;
    public int score;

    public PlayerMatchStats(string name)
    {
        playerName = name;
        kills = 0;
        deaths = 0;
        killStreak = 0;
        score = 0;
    }
}