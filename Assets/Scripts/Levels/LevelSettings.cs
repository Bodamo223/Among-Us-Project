using UnityEngine;

/// <summary>
/// Holds per-level tuning values and scene-local Transform references configured in the Inspector.
/// </summary>
public class LevelSettings : MonoBehaviour
{
    [Header("Level Identity")]
    [SerializeField] private int levelNumber = 1;
    [SerializeField] private string levelName = "The Spaceship";
    [SerializeField] private Color themeColor = Color.blue;
    [SerializeField] private Sprite cutsceneSprite;

    [Header("Gameplay Tuning")]
    [SerializeField] private float botMoveSpeed = 3f;
    [SerializeField] private float killCooldown = 30f;
    [SerializeField] private int tasksPerCrewmate = 2;
    [SerializeField] private int roomCount = 4;

    [Header("Map References")]
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private Transform centralHallPoint;

    public int LevelNumber => levelNumber;
    public string LevelName => levelName;
    public Color ThemeColor => themeColor;
    public Sprite CutsceneSprite => cutsceneSprite;
    public float BotMoveSpeed => botMoveSpeed;
    public float KillCooldown => killCooldown;
    public int TasksPerCrewmate => tasksPerCrewmate;
    public int RoomCount => roomCount;
    public Transform[] SpawnPoints => spawnPoints;
    public Transform CentralHallPoint => centralHallPoint;

    public bool ValidateSettings()
    {
        bool isValid = true;

        if (!GameConfiguration.IsValidLevel(levelNumber))
        {
            Debug.LogError($"LevelSettings: Invalid levelNumber ({levelNumber}). Expected 1..3.", this);
            isValid = false;
        }

        if (string.IsNullOrWhiteSpace(levelName))
        {
            Debug.LogError("LevelSettings: levelName cannot be empty.", this);
            isValid = false;
        }

        if (botMoveSpeed <= 0f)
        {
            Debug.LogError($"LevelSettings: botMoveSpeed ({botMoveSpeed}) must be greater than 0.", this);
            isValid = false;
        }

        if (killCooldown <= 0f)
        {
            Debug.LogError($"LevelSettings: killCooldown ({killCooldown}) must be greater than 0.", this);
            isValid = false;
        }

        if (tasksPerCrewmate <= 0)
        {
            Debug.LogError($"LevelSettings: tasksPerCrewmate ({tasksPerCrewmate}) must be greater than 0.", this);
            isValid = false;
        }

        if (roomCount <= 0)
        {
            Debug.LogError($"LevelSettings: roomCount ({roomCount}) must be greater than 0.", this);
            isValid = false;
        }

        if (centralHallPoint == null)
        {
            Debug.LogError("LevelSettings: centralHallPoint reference is missing.", this);
            isValid = false;
        }

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("LevelSettings: spawnPoints array is missing or empty.", this);
            isValid = false;
        }
        else
        {
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i] == null)
                {
                    Debug.LogError($"LevelSettings: spawnPoints[{i}] is null.", this);
                    isValid = false;
                }
            }
        }

        return isValid;
    }
}
