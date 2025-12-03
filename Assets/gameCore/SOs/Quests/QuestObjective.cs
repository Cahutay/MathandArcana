using UnityEngine;

[System.Serializable]
public class QuestObjective
{
    public string targetName;        // exact match
    public string targetKeyword;     // keyword ng name like "Gnoll"
    public int requiredCount = 1;    // gano karami
    public int currentCount = 0;

    public bool IsComplete => currentCount >= requiredCount;

    public bool MatchesEnemy(string enemyName)
    {
        if (!string.IsNullOrEmpty(targetName) && enemyName == targetName)
            return true;

        if (!string.IsNullOrEmpty(targetKeyword) && enemyName.Contains(targetKeyword))
            return true;

        return false;
    }

    public void IncrementProgress()
    {
        currentCount = Mathf.Min(currentCount + 1, requiredCount);
    }
}
