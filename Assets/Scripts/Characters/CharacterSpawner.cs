using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns the human player and bot characters with unique IDs, names, colors, and spawn positions.
/// </summary>
public class CharacterSpawner : MonoBehaviour
{
    private struct ColorOption
    {
        public readonly string Name;
        public readonly Color Color;

        public ColorOption(string name, Color32 color)
        {
            Name = name;
            Color = color;
        }
    }

    private static readonly ColorOption[] ApprovedColors =
    {
        new ColorOption("Red", new Color32(0xC5, 0x11, 0x11, 255)),     // #C51111
        new ColorOption("Blue", new Color32(0x13, 0x2E, 0xD1, 255)),    // #132ED1
        new ColorOption("Green", new Color32(0x11, 0x7F, 0x2D, 255)),   // #117F2D
        new ColorOption("Pink", new Color32(0xED, 0x54, 0xBA, 255)),    // #ED54BA
        new ColorOption("Orange", new Color32(0xEF, 0x7D, 0x0D, 255)),  // #EF7D0D
        new ColorOption("Yellow", new Color32(0xF5, 0xF5, 0x57, 255)),  // #F5F557
        new ColorOption("Black", new Color32(0x3F, 0x47, 0x4E, 255)),   // #3F474E
        new ColorOption("White", new Color32(0xD6, 0xE0, 0xF0, 255)),   // #D6E0F0
        new ColorOption("Purple", new Color32(0x6B, 0x2F, 0xBC, 255)),  // #6B2FBC
        new ColorOption("Brown", new Color32(0x71, 0x49, 0x1E, 255)),   // #71491E
        new ColorOption("Cyan", new Color32(0x38, 0xFE, 0xDC, 255)),    // #38FEDC
        new ColorOption("Lime", new Color32(0x50, 0xEF, 0x39, 255))     // #50EF39
    };

    private static readonly string[] PresetBotNames =
    {
        "Nova", "Orion", "Vega", "Atlas", "Echo", "Lyra", "Pulse",
        "Cosmo", "Drift", "Spark", "Zeta", "Astro", "Comet", "Orbit"
    };

    private const string PlayerNameKey = "PlayerName";
    private const string PlayerColorKey = "PlayerColor";
    private const string DefaultPlayerName = "Player";
    private const string DefaultPlayerColor = "Red";

    [Header("Spawn References")]
    [SerializeField] private GameObject humanPrefab;
    [SerializeField] private GameObject botPrefab;
    [SerializeField] private Transform charactersParent;

    public List<Character> SpawnCharacters(LevelSettings levelSettings)
    {
        List<Character> spawnedCharacters = new List<Character>();

        if (!ValidateSpawnInputs(levelSettings))
        {
            return spawnedCharacters;
        }

        int totalPlayers = GameConfiguration.TotalPlayers;

        string humanName = GetSanitizedPlayerName();
        ColorOption humanColor = GetSelectedPlayerColor();

        List<Transform> shuffledSpawnPoints = BuildShuffledSpawnPoints(levelSettings.SpawnPoints);
        List<string> availableBotNames = BuildShuffledBotNames(humanName);
        List<ColorOption> availableBotColors = BuildShuffledBotColors(humanColor.Name);

        for (int i = 0; i < totalPlayers; i++)
        {
            bool isHuman = i == 0;
            string displayName = isHuman ? humanName : availableBotNames[i - 1];
            ColorOption colorOption = isHuman ? humanColor : availableBotColors[i - 1];
            Transform spawnPoint = shuffledSpawnPoints[i];
            GameObject prefab = isHuman ? humanPrefab : botPrefab;

            GameObject instance = Instantiate(prefab, spawnPoint.position, Quaternion.identity, charactersParent);
            Character character = instance.GetComponent<Character>();
            if (character == null)
            {
                Debug.LogError($"CharacterSpawner: Spawned prefab '{prefab.name}' is missing a Character component.", this);
                Destroy(instance);
                CleanupSpawnedCharacters(spawnedCharacters);
                return new List<Character>();
            }

            instance.name = isHuman ? $"Human_{displayName}" : $"Bot_{i}_{displayName}";
            character.Initialize(i, displayName, colorOption.Color, colorOption.Name, isHuman);
            spawnedCharacters.Add(character);
        }

        return spawnedCharacters;
    }

    private bool ValidateSpawnInputs(LevelSettings levelSettings)
    {
        if (levelSettings == null)
        {
            Debug.LogError("CharacterSpawner: LevelSettings is null.", this);
            return false;
        }

        if (humanPrefab == null)
        {
            Debug.LogError("CharacterSpawner: humanPrefab is not assigned.", this);
            return false;
        }

        if (botPrefab == null)
        {
            Debug.LogError("CharacterSpawner: botPrefab is not assigned.", this);
            return false;
        }

        int totalPlayers = GameConfiguration.TotalPlayers;
        int impostorCount = GameConfiguration.ImpostorCount;
        if (!GameConfiguration.IsValidConfiguration(totalPlayers, impostorCount))
        {
            Debug.LogError($"CharacterSpawner: Invalid match configuration ({totalPlayers} players, {impostorCount} impostors).", this);
            return false;
        }

        Transform[] spawnPoints = levelSettings.SpawnPoints;
        if (spawnPoints == null || spawnPoints.Length < totalPlayers)
        {
            int count = spawnPoints == null ? 0 : spawnPoints.Length;
            Debug.LogError($"CharacterSpawner: Not enough spawn points ({count}) for {totalPlayers} players.", this);
            return false;
        }

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] == null)
            {
                Debug.LogError($"CharacterSpawner: SpawnPoints[{i}] is null.", this);
                return false;
            }
        }

        return true;
    }

    private static string GetSanitizedPlayerName()
    {
        string rawName = PlayerPrefs.GetString(PlayerNameKey, DefaultPlayerName);
        string trimmed = string.IsNullOrEmpty(rawName) ? string.Empty : rawName.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return DefaultPlayerName;
        }

        if (trimmed.Length > GameConstants.MaxPlayerNameLength)
        {
            return trimmed.Substring(0, GameConstants.MaxPlayerNameLength);
        }

        return trimmed;
    }

    private static ColorOption GetSelectedPlayerColor()
    {
        string savedColor = PlayerPrefs.GetString(PlayerColorKey, DefaultPlayerColor);
        string trimmedColor = string.IsNullOrEmpty(savedColor) ? string.Empty : savedColor.Trim();

        for (int i = 0; i < ApprovedColors.Length; i++)
        {
            if (string.Equals(ApprovedColors[i].Name, trimmedColor, StringComparison.OrdinalIgnoreCase))
            {
                return ApprovedColors[i];
            }
        }

        return ApprovedColors[0];
    }

    private static List<Transform> BuildShuffledSpawnPoints(Transform[] spawnPoints)
    {
        List<Transform> points = new List<Transform>(spawnPoints);
        ShuffleList(points);
        return points;
    }

    private static List<string> BuildShuffledBotNames(string humanName)
    {
        List<string> candidates = new List<string>();
        HashSet<string> usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            humanName
        };

        for (int i = 0; i < PresetBotNames.Length; i++)
        {
            string candidate = PresetBotNames[i];
            if (usedNames.Add(candidate))
            {
                candidates.Add(candidate);
            }
        }

        ShuffleList(candidates);
        return candidates;
    }

    private static List<ColorOption> BuildShuffledBotColors(string humanColorName)
    {
        List<ColorOption> candidates = new List<ColorOption>();

        for (int i = 0; i < ApprovedColors.Length; i++)
        {
            if (!string.Equals(ApprovedColors[i].Name, humanColorName, StringComparison.OrdinalIgnoreCase))
            {
                candidates.Add(ApprovedColors[i]);
            }
        }

        ShuffleList(candidates);
        return candidates;
    }

    private static void ShuffleList<T>(List<T> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);
            T temp = items[i];
            items[i] = items[swapIndex];
            items[swapIndex] = temp;
        }
    }

    private static void CleanupSpawnedCharacters(List<Character> characters)
    {
        for (int i = 0; i < characters.Count; i++)
        {
            if (characters[i] != null)
            {
                Destroy(characters[i].gameObject);
            }
        }
    }
}
