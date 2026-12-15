/// <summary>
/// Tracks one assigned task for a character, including per-towel state for the Towels task.
/// </summary>
[System.Serializable]
public class TaskAssignment
{
    public int characterId;
    public TaskType taskType;
    public bool isCompleted;
    public bool[] towelsCollected = new bool[4];

    public TaskAssignment(int characterId, TaskType taskType)
    {
        this.characterId = characterId;
        this.taskType = taskType;
        isCompleted = false;
        towelsCollected = new bool[4];
    }

    public bool IsTowelCollected(int index)
    {
        if (towelsCollected == null || index < 0 || index >= towelsCollected.Length)
        {
            return false;
        }

        return towelsCollected[index];
    }

    public bool MarkTowelCollected(int index)
    {
        if (index < 0 || index >= 4)
        {
            return false;
        }

        if (towelsCollected == null || towelsCollected.Length != 4)
        {
            towelsCollected = new bool[4];
        }

        if (towelsCollected[index])
        {
            return false;
        }

        towelsCollected[index] = true;
        return true;
    }

    public int GetCollectedTowelCount()
    {
        if (towelsCollected == null)
        {
            return 0;
        }

        int count = 0;
        for (int i = 0; i < towelsCollected.Length; i++)
        {
            if (towelsCollected[i])
            {
                count++;
            }
        }

        return count;
    }

    public bool AreAllTowelsCollected()
    {
        return GetCollectedTowelCount() >= 4;
    }
}
