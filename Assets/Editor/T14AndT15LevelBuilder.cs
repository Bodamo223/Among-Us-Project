using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor utility that generates procedural map/cutscene sprites and builds Level2 (T14)
/// and Level3 (T15) scenes wired identically to T13SceneAndPrefabBuilder.
/// </summary>
public static class T14AndT15LevelBuilder
{
    private const int WallLayer = 8;

    private const string GameSystemsPrefabPath = "Assets/Prefabs/Gameplay/GameSystems.prefab";
    private const string GameplayCanvasPrefabPath = "Assets/Prefabs/UI/GameplayCanvas.prefab";

    [MenuItem("AmongUs/Build T14 Level2")]
    public static void BuildLevel2()
    {
        EnsureFolder("Assets/Art/Maps/Level2");
        EnsureFolder("Assets/Scenes");

        SaveSpritePng("Assets/Art/Maps/Level2/StationFloor.png", DrawStationFloor());
        SaveSpritePng("Assets/Art/Maps/Level2/StationWall.png", DrawStationWall());
        SaveSpritePng("Assets/Art/Maps/Level2/StationCutscene.png", DrawStationCutscene());

        BuildLevel2Scene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("T14AndT15LevelBuilder: Completed building Level2 (T14).");
    }

    [MenuItem("AmongUs/Build T15 Level3")]
    public static void BuildLevel3()
    {
        EnsureFolder("Assets/Art/Maps/Level3");
        EnsureFolder("Assets/Scenes");

        SaveSpritePng("Assets/Art/Maps/Level3/AlienFloor.png", DrawAlienFloor());
        SaveSpritePng("Assets/Art/Maps/Level3/AlienWall.png", DrawAlienWall());
        SaveSpritePng("Assets/Art/Maps/Level3/AlienCutscene.png", DrawAlienCutscene());

        BuildLevel3Scene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("T14AndT15LevelBuilder: Completed building Level3 (T15).");
    }

    #region Procedural Sprites

    private static Texture2D DrawStationFloor()
    {
        const int size = 64;
        Color baseColor = Hex("#2B2623");
        Color gridColor = Hex("#463930");
        Texture2D tex = CreateTexture(size, size, baseColor);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (x == 0 || y == 0 || x == 32 || y == 32)
                {
                    tex.SetPixel(x, y, gridColor);
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawStationWall()
    {
        const int size = 64;
        Color wallDark = Hex("#24150E");
        Color bevel = Hex("#C2641A");
        Texture2D tex = CreateTexture(size, size, wallDark);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (x < 4 || x >= size - 4 || y < 4 || y >= size - 4)
                {
                    tex.SetPixel(x, y, bevel);
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawStationCutscene()
    {
        const int w = 512;
        const int h = 288;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color top = Hex("#1F1209");
        Color bottom = Hex("#B85A14");

        for (int y = 0; y < h; y++)
        {
            float t = (float)y / (h - 1);
            Color row = Color.Lerp(bottom, top, t);
            for (int x = 0; x < w; x++)
            {
                tex.SetPixel(x, y, row);
            }
        }

        DrawStars(tex, w, h, 1402);

        Color ringColor = Hex("#5E6978");
        Color ringLight = Hex("#8D99A8");
        Color coreColor = Hex("#EF7D0D");
        Color window = Hex("#FFE0A3");
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float dist = p.magnitude;
                bool inRing = dist >= 56f && dist <= 82f;
                bool inSpokeH = Mathf.Abs(p.y) <= 8f && Mathf.Abs(p.x) <= 78f;
                bool inSpokeV = Mathf.Abs(p.x) <= 8f && Mathf.Abs(p.y) <= 78f;
                bool inHub = dist <= 26f;

                if (inHub)
                {
                    tex.SetPixel(x, y, dist <= 12f ? window : coreColor);
                }
                else if (inRing || inSpokeH || inSpokeV)
                {
                    tex.SetPixel(x, y, p.y > 0f ? ringLight : ringColor);
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawAlienFloor()
    {
        const int size = 64;
        Color baseColor = Hex("#211638");
        Color gridColor = Hex("#352459");
        Texture2D tex = CreateTexture(size, size, baseColor);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (x == 0 || y == 0 || (x == 32 && y % 2 == 0) || (y == 32 && x % 2 == 0))
                {
                    tex.SetPixel(x, y, gridColor);
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawAlienWall()
    {
        const int size = 64;
        Color wallDark = Hex("#160D26");
        Color bevel = Hex("#6B2FBC");
        Texture2D tex = CreateTexture(size, size, wallDark);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (x < 4 || x >= size - 4 || y < 4 || y >= size - 4)
                {
                    tex.SetPixel(x, y, bevel);
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawAlienCutscene()
    {
        const int w = 512;
        const int h = 288;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color top = Hex("#120824");
        Color bottom = Hex("#52238F");

        for (int y = 0; y < h; y++)
        {
            float t = (float)y / (h - 1);
            Color row = Color.Lerp(bottom, top, t);
            for (int x = 0; x < w; x++)
            {
                tex.SetPixel(x, y, row);
            }
        }

        DrawStars(tex, w, h, 1503);

        Color ground = Hex("#281345");
        Color dome = Hex("#6B2FBC");
        Color domeGlow = Hex("#B983FF");
        Color spire = Hex("#3B1C66");
        Vector2 center = new Vector2(w * 0.5f, 88f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (y < 76)
                {
                    tex.SetPixel(x, y, ground);
                    continue;
                }

                Vector2 p = new Vector2(x, y) - center;
                float dDome = p.magnitude - 58f;
                bool inLeftSpire = x >= 150 && x <= 178 && y >= 76 && y <= 165;
                bool inRightSpire = x >= 334 && x <= 362 && y >= 76 && y <= 155;

                if (dDome <= 0f && y >= 76)
                {
                    tex.SetPixel(x, y, dDome > -8f ? domeGlow : dome);
                }
                else if (inLeftSpire || inRightSpire)
                {
                    tex.SetPixel(x, y, spire);
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static void DrawStars(Texture2D tex, int w, int h, int seed)
    {
        System.Random rng = new System.Random(seed);
        for (int i = 0; i < 120; i++)
        {
            int sx = rng.Next(4, w - 4);
            int sy = rng.Next(4, h - 4);
            int r = i % 5 == 0 ? 2 : 1;
            Color starColor = new Color(0.92f, 0.94f, 1f, rng.Next(5, 11) / 10f);
            for (int dy = -r + 1; dy < r; dy++)
            {
                for (int dx = -r + 1; dx < r; dx++)
                {
                    tex.SetPixel(sx + dx, sy + dy, starColor);
                }
            }
        }
    }

    #endregion

    #region Level 2 Scene

    private static void BuildLevel2Scene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Sprite floorSprite = LoadRequired<Sprite>("Assets/Art/Maps/Level2/StationFloor.png");
        Sprite wallSprite = LoadRequired<Sprite>("Assets/Art/Maps/Level2/StationWall.png");
        Sprite cutsceneSprite = LoadRequired<Sprite>("Assets/Art/Maps/Level2/StationCutscene.png");
        Sprite buttonSprite = LoadRequired<Sprite>("Assets/Art/Objects/EmergencyButton.png");
        Sprite taskSprite = LoadRequired<Sprite>("Assets/Art/Objects/TaskStation.png");

        CreateMainCamera(Hex("#1F1209"));

        GameObject mapRoot = new GameObject("Map");
        GameObject floorsRoot = CreateChild(mapRoot, "Floors");
        GameObject wallsRoot = CreateChild(mapRoot, "Walls");
        wallsRoot.layer = WallLayer;

        // Central Hall (12x22): x in [-6, 6], y in [-11, 11]
        CreateFloorBlock(floorsRoot, "CentralHall", floorSprite, Vector2.zero, new Vector2(12f, 22f));
        CreateWallBlock(wallsRoot, "Hall_Bottom", wallSprite, new Vector2(0f, -11.5f), new Vector2(14f, 1f));
        CreateWallBlock(wallsRoot, "Hall_Top_Left", wallSprite, new Vector2(-4.25f, 11.5f), new Vector2(5.5f, 1f));
        CreateWallBlock(wallsRoot, "Hall_Top_Right", wallSprite, new Vector2(4.25f, 11.5f), new Vector2(5.5f, 1f));

        CreateWallBlock(wallsRoot, "Hall_Left_Top", wallSprite, new Vector2(-6.5f, 9.75f), new Vector2(1f, 2.5f));
        CreateWallBlock(wallsRoot, "Hall_Left_Mid", wallSprite, new Vector2(-6.5f, 0f), new Vector2(1f, 11f));
        CreateWallBlock(wallsRoot, "Hall_Left_Bottom", wallSprite, new Vector2(-6.5f, -9.75f), new Vector2(1f, 2.5f));

        CreateWallBlock(wallsRoot, "Hall_Right_Top", wallSprite, new Vector2(6.5f, 9.75f), new Vector2(1f, 2.5f));
        CreateWallBlock(wallsRoot, "Hall_Right_Mid", wallSprite, new Vector2(6.5f, 0f), new Vector2(1f, 11f));
        CreateWallBlock(wallsRoot, "Hall_Right_Bottom", wallSprite, new Vector2(6.5f, -9.75f), new Vector2(1f, 2.5f));

        // 4 Side Rooms (Reactor, MedBay, Navigation, Storage) + Corridors
        CreateSideRoomAndCorridor(floorsRoot, wallsRoot, floorSprite, wallSprite, "Reactor", -1f, 7f, 6f);
        CreateSideRoomAndCorridor(floorsRoot, wallsRoot, floorSprite, wallSprite, "MedBay", -1f, -7f, 6f);
        CreateSideRoomAndCorridor(floorsRoot, wallsRoot, floorSprite, wallSprite, "Navigation", 1f, 7f, 6f);
        CreateSideRoomAndCorridor(floorsRoot, wallsRoot, floorSprite, wallSprite, "Storage", 1f, -7f, 6f);

        // 5th Room: Communications (top-center, center (0, 16))
        CreateVerticalRoomAndCorridor(floorsRoot, wallsRoot, floorSprite, wallSprite, "Communications", 1f, 11f);

        // CentralHallPoint & SpawnPoints
        GameObject centralHallPoint = CreateChild(mapRoot, "CentralHallPoint");
        centralHallPoint.transform.position = Vector3.zero;
        Transform[] spawnPoints = CreateSpawnPoints(mapRoot, 10, 2.4f);

        // EmergencyButton
        EmergencyButton emergencyButton = CreateEmergencyButton(mapRoot, buttonSprite, new Vector3(0f, 0.9f, 0f));

        // 4 TaskLocations
        GameObject tasksRoot = CreateChild(mapRoot, "TaskLocations");
        CreateTaskLocation(tasksRoot, "Task_Wiring_Reactor", TaskType.Wiring, new Vector3(-11f, 7.8f, 0f), taskSprite);
        CreateTaskLocation(tasksRoot, "Task_Download_MedBay", TaskType.Download, new Vector3(-11f, -6.2f, 0f), taskSprite);
        CreateTaskLocation(tasksRoot, "Task_SwipeCard_Navigation", TaskType.SwipeCard, new Vector3(11f, 7.8f, 0f), taskSprite);
        CreateTaskLocation(tasksRoot, "Task_Towels_Storage", TaskType.Towels, new Vector3(11f, -6.2f, 0f), taskSprite);

        // Waypoints
        GameObject waypointsRoot = CreateChild(mapRoot, "Waypoints");
        CreateWaypoint(waypointsRoot, "HallCenter", "Central Hall", true, Vector3.zero, null);

        Waypoint reactorDoor = CreateWaypoint(waypointsRoot, "ReactorDoorWaypoint", "Central Hall", false, new Vector3(-5f, 7f, 0f), null);
        Waypoint medBayDoor = CreateWaypoint(waypointsRoot, "MedBayDoorWaypoint", "Central Hall", false, new Vector3(-5f, -7f, 0f), null);
        Waypoint navDoor = CreateWaypoint(waypointsRoot, "NavigationDoorWaypoint", "Central Hall", false, new Vector3(5f, 7f, 0f), null);
        Waypoint storageDoor = CreateWaypoint(waypointsRoot, "StorageDoorWaypoint", "Central Hall", false, new Vector3(5f, -7f, 0f), null);
        Waypoint commsDoor = CreateWaypoint(waypointsRoot, "CommunicationsDoorWaypoint", "Central Hall", false, new Vector3(0f, 10f, 0f), null);

        CreateRoomWaypoint(waypointsRoot, "ReactorWaypoint", "Reactor", new Vector3(-11f, 7f, 0f), reactorDoor);
        CreateRoomWaypoint(waypointsRoot, "MedBayWaypoint", "MedBay", new Vector3(-11f, -7f, 0f), medBayDoor);
        CreateRoomWaypoint(waypointsRoot, "NavigationWaypoint", "Navigation", new Vector3(11f, 7f, 0f), navDoor);
        CreateRoomWaypoint(waypointsRoot, "StorageWaypoint", "Storage", new Vector3(11f, -7f, 0f), storageDoor);
        CreateRoomWaypoint(waypointsRoot, "CommunicationsWaypoint", "Communications", new Vector3(0f, 16f, 0f), commsDoor);

        // LevelSettings
        LevelSettings levelSettings = CreateLevelSettings(
            levelNumber: 2,
            levelName: "The Space Station",
            themeColor: new Color(0.937f, 0.490f, 0.051f, 1f),
            cutsceneSprite: cutsceneSprite,
            botMoveSpeed: 3.5f,
            killCooldown: 25f,
            tasksPerCrewmate: 3,
            roomCount: 5,
            spawnPoints: spawnPoints,
            centralHallPoint: centralHallPoint.transform);

        WireSharedLevelSystems(scene, levelSettings, emergencyButton);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Level2.unity");
    }

    #endregion

    #region Level 3 Scene

    private static void BuildLevel3Scene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Sprite floorSprite = LoadRequired<Sprite>("Assets/Art/Maps/Level3/AlienFloor.png");
        Sprite wallSprite = LoadRequired<Sprite>("Assets/Art/Maps/Level3/AlienWall.png");
        Sprite cutsceneSprite = LoadRequired<Sprite>("Assets/Art/Maps/Level3/AlienCutscene.png");
        Sprite buttonSprite = LoadRequired<Sprite>("Assets/Art/Objects/EmergencyButton.png");
        Sprite taskSprite = LoadRequired<Sprite>("Assets/Art/Objects/TaskStation.png");

        CreateMainCamera(Hex("#120824"));

        GameObject mapRoot = new GameObject("Map");
        GameObject floorsRoot = CreateChild(mapRoot, "Floors");
        GameObject wallsRoot = CreateChild(mapRoot, "Walls");
        wallsRoot.layer = WallLayer;

        // Central Hall (14x24): x in [-7, 7], y in [-12, 12]
        CreateFloorBlock(floorsRoot, "CentralHall", floorSprite, Vector2.zero, new Vector2(14f, 24f));

        CreateWallBlock(wallsRoot, "Hall_Top_Left", wallSprite, new Vector2(-4.75f, 12.5f), new Vector2(6.5f, 1f));
        CreateWallBlock(wallsRoot, "Hall_Top_Right", wallSprite, new Vector2(4.75f, 12.5f), new Vector2(6.5f, 1f));
        CreateWallBlock(wallsRoot, "Hall_Bottom_Left", wallSprite, new Vector2(-4.75f, -12.5f), new Vector2(6.5f, 1f));
        CreateWallBlock(wallsRoot, "Hall_Bottom_Right", wallSprite, new Vector2(4.75f, -12.5f), new Vector2(6.5f, 1f));

        CreateWallBlock(wallsRoot, "Hall_Left_Top", wallSprite, new Vector2(-7.5f, 10.75f), new Vector2(1f, 2.5f));
        CreateWallBlock(wallsRoot, "Hall_Left_Mid", wallSprite, new Vector2(-7.5f, 0f), new Vector2(1f, 13f));
        CreateWallBlock(wallsRoot, "Hall_Left_Bottom", wallSprite, new Vector2(-7.5f, -10.75f), new Vector2(1f, 2.5f));

        CreateWallBlock(wallsRoot, "Hall_Right_Top", wallSprite, new Vector2(7.5f, 10.75f), new Vector2(1f, 2.5f));
        CreateWallBlock(wallsRoot, "Hall_Right_Mid", wallSprite, new Vector2(7.5f, 0f), new Vector2(1f, 13f));
        CreateWallBlock(wallsRoot, "Hall_Right_Bottom", wallSprite, new Vector2(7.5f, -10.75f), new Vector2(1f, 2.5f));

        // 4 Side Rooms (BioLab, Reactor, Armory, Cargo) + Corridors
        CreateSideRoomAndCorridor(floorsRoot, wallsRoot, floorSprite, wallSprite, "BioLab", -1f, 8f, 7f);
        CreateSideRoomAndCorridor(floorsRoot, wallsRoot, floorSprite, wallSprite, "Reactor", -1f, -8f, 7f);
        CreateSideRoomAndCorridor(floorsRoot, wallsRoot, floorSprite, wallSprite, "Armory", 1f, 8f, 7f);
        CreateSideRoomAndCorridor(floorsRoot, wallsRoot, floorSprite, wallSprite, "Cargo", 1f, -8f, 7f);

        // 2 Vertical Rooms (Observatory top, Comms bottom)
        CreateVerticalRoomAndCorridor(floorsRoot, wallsRoot, floorSprite, wallSprite, "Observatory", 1f, 12f);
        CreateVerticalRoomAndCorridor(floorsRoot, wallsRoot, floorSprite, wallSprite, "Comms", -1f, 12f);

        // CentralHallPoint & SpawnPoints
        GameObject centralHallPoint = CreateChild(mapRoot, "CentralHallPoint");
        centralHallPoint.transform.position = Vector3.zero;
        Transform[] spawnPoints = CreateSpawnPoints(mapRoot, 10, 2.6f);

        // EmergencyButton
        EmergencyButton emergencyButton = CreateEmergencyButton(mapRoot, buttonSprite, new Vector3(0f, 0.9f, 0f));

        // 4 TaskLocations
        GameObject tasksRoot = CreateChild(mapRoot, "TaskLocations");
        CreateTaskLocation(tasksRoot, "Task_Download_BioLab", TaskType.Download, new Vector3(-12f, 8.8f, 0f), taskSprite);
        CreateTaskLocation(tasksRoot, "Task_Wiring_Reactor", TaskType.Wiring, new Vector3(-12f, -7.2f, 0f), taskSprite);
        CreateTaskLocation(tasksRoot, "Task_SwipeCard_Armory", TaskType.SwipeCard, new Vector3(12f, 8.8f, 0f), taskSprite);
        CreateTaskLocation(tasksRoot, "Task_Towels_Cargo", TaskType.Towels, new Vector3(12f, -7.2f, 0f), taskSprite);

        // Waypoints
        GameObject waypointsRoot = CreateChild(mapRoot, "Waypoints");
        CreateWaypoint(waypointsRoot, "HallCenter", "Central Hall", true, Vector3.zero, null);

        Waypoint bioLabDoor = CreateWaypoint(waypointsRoot, "BioLabDoorWaypoint", "Central Hall", false, new Vector3(-6f, 8f, 0f), null);
        Waypoint reactorDoor = CreateWaypoint(waypointsRoot, "ReactorDoorWaypoint", "Central Hall", false, new Vector3(-6f, -8f, 0f), null);
        Waypoint armoryDoor = CreateWaypoint(waypointsRoot, "ArmoryDoorWaypoint", "Central Hall", false, new Vector3(6f, 8f, 0f), null);
        Waypoint cargoDoor = CreateWaypoint(waypointsRoot, "CargoDoorWaypoint", "Central Hall", false, new Vector3(6f, -8f, 0f), null);
        Waypoint obsDoor = CreateWaypoint(waypointsRoot, "ObservatoryDoorWaypoint", "Central Hall", false, new Vector3(0f, 11f, 0f), null);
        Waypoint commsDoor = CreateWaypoint(waypointsRoot, "CommsDoorWaypoint", "Central Hall", false, new Vector3(0f, -11f, 0f), null);

        CreateRoomWaypoint(waypointsRoot, "BioLabWaypoint", "BioLab", new Vector3(-12f, 8f, 0f), bioLabDoor);
        CreateRoomWaypoint(waypointsRoot, "ReactorWaypoint", "Reactor", new Vector3(-12f, -8f, 0f), reactorDoor);
        CreateRoomWaypoint(waypointsRoot, "ArmoryWaypoint", "Armory", new Vector3(12f, 8f, 0f), armoryDoor);
        CreateRoomWaypoint(waypointsRoot, "CargoWaypoint", "Cargo", new Vector3(12f, -8f, 0f), cargoDoor);
        CreateRoomWaypoint(waypointsRoot, "ObservatoryWaypoint", "Observatory", new Vector3(0f, 17f, 0f), obsDoor);
        CreateRoomWaypoint(waypointsRoot, "CommsWaypoint", "Comms", new Vector3(0f, -17f, 0f), commsDoor);

        // LevelSettings
        LevelSettings levelSettings = CreateLevelSettings(
            levelNumber: 3,
            levelName: "The Alien Base",
            themeColor: new Color(0.420f, 0.184f, 0.737f, 1f),
            cutsceneSprite: cutsceneSprite,
            botMoveSpeed: 4f,
            killCooldown: 20f,
            tasksPerCrewmate: 4,
            roomCount: 6,
            spawnPoints: spawnPoints,
            centralHallPoint: centralHallPoint.transform);

        WireSharedLevelSystems(scene, levelSettings, emergencyButton);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Level3.unity");
    }

    #endregion

    #region Map & Shared Scene Wiring Helpers

    private static void CreateSideRoomAndCorridor(
        GameObject floorsRoot,
        GameObject wallsRoot,
        Sprite floorSprite,
        Sprite wallSprite,
        string roomName,
        float xDir,
        float roomY,
        float hallHalfWidth)
    {
        float corridorCenterX = xDir * (hallHalfWidth + 1f);
        float roomCenterX = xDir * (hallHalfWidth + 5f);
        float innerWallX = xDir * (hallHalfWidth + 1.5f);
        float outerWallX = xDir * (hallHalfWidth + 8.5f);

        CreateFloorBlock(floorsRoot, $"Corridor_{roomName}", floorSprite, new Vector2(corridorCenterX, roomY), new Vector2(2f, 3f));
        CreateFloorBlock(floorsRoot, roomName, floorSprite, new Vector2(roomCenterX, roomY), new Vector2(6f, 6f));

        CreateWallBlock(wallsRoot, $"Corridor_{roomName}_Top", wallSprite, new Vector2(corridorCenterX, roomY + 2f), new Vector2(2f, 1f));
        CreateWallBlock(wallsRoot, $"Corridor_{roomName}_Bottom", wallSprite, new Vector2(corridorCenterX, roomY - 2f), new Vector2(2f, 1f));

        CreateWallBlock(wallsRoot, $"{roomName}_Outer", wallSprite, new Vector2(outerWallX, roomY), new Vector2(1f, 8f));
        CreateWallBlock(wallsRoot, $"{roomName}_Top", wallSprite, new Vector2(roomCenterX, roomY + 3.5f), new Vector2(6f, 1f));
        CreateWallBlock(wallsRoot, $"{roomName}_Bottom", wallSprite, new Vector2(roomCenterX, roomY - 3.5f), new Vector2(6f, 1f));
        CreateWallBlock(wallsRoot, $"{roomName}_Inner_Top", wallSprite, new Vector2(innerWallX, roomY + 2.75f), new Vector2(1f, 2.5f));
        CreateWallBlock(wallsRoot, $"{roomName}_Inner_Bottom", wallSprite, new Vector2(innerWallX, roomY - 2.75f), new Vector2(1f, 2.5f));
    }

    private static void CreateVerticalRoomAndCorridor(
        GameObject floorsRoot,
        GameObject wallsRoot,
        Sprite floorSprite,
        Sprite wallSprite,
        string roomName,
        float yDir,
        float hallHalfHeight)
    {
        float corridorCenterY = yDir * (hallHalfHeight + 1f);
        float roomCenterY = yDir * (hallHalfHeight + 5f);
        float innerWallY = yDir * (hallHalfHeight + 1.5f);
        float outerWallY = yDir * (hallHalfHeight + 8.5f);

        CreateFloorBlock(floorsRoot, $"Corridor_{roomName}", floorSprite, new Vector2(0f, corridorCenterY), new Vector2(3f, 2f));
        CreateFloorBlock(floorsRoot, roomName, floorSprite, new Vector2(0f, roomCenterY), new Vector2(6f, 6f));

        CreateWallBlock(wallsRoot, $"Corridor_{roomName}_Left", wallSprite, new Vector2(-2f, corridorCenterY), new Vector2(1f, 2f));
        CreateWallBlock(wallsRoot, $"Corridor_{roomName}_Right", wallSprite, new Vector2(2f, corridorCenterY), new Vector2(1f, 2f));

        CreateWallBlock(wallsRoot, $"{roomName}_Outer", wallSprite, new Vector2(0f, outerWallY), new Vector2(8f, 1f));
        CreateWallBlock(wallsRoot, $"{roomName}_Left", wallSprite, new Vector2(-3.5f, roomCenterY), new Vector2(1f, 6f));
        CreateWallBlock(wallsRoot, $"{roomName}_Right", wallSprite, new Vector2(3.5f, roomCenterY), new Vector2(1f, 6f));
        CreateWallBlock(wallsRoot, $"{roomName}_Inner_Left", wallSprite, new Vector2(-2.75f, innerWallY), new Vector2(2.5f, 1f));
        CreateWallBlock(wallsRoot, $"{roomName}_Inner_Right", wallSprite, new Vector2(2.75f, innerWallY), new Vector2(2.5f, 1f));
    }

    private static Camera CreateMainCamera(Color bgColor)
    {
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.backgroundColor = bgColor;
        camObj.AddComponent<AudioListener>();
        camObj.transform.position = new Vector3(0f, 0f, -10f);
        return cam;
    }

    private static Transform[] CreateSpawnPoints(GameObject mapRoot, int count, float radius)
    {
        GameObject spawnRoot = CreateChild(mapRoot, "SpawnPoints");
        Transform[] spawnPoints = new Transform[count];
        for (int i = 0; i < count; i++)
        {
            float angle = i * (Mathf.PI * 2f / count);
            Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            GameObject sp = CreateChild(spawnRoot, $"SpawnPoint_{i + 1}");
            sp.transform.position = pos;
            spawnPoints[i] = sp.transform;
        }
        return spawnPoints;
    }

    private static EmergencyButton CreateEmergencyButton(GameObject mapRoot, Sprite sprite, Vector3 pos)
    {
        GameObject buttonObj = CreateChild(mapRoot, "EmergencyButton");
        buttonObj.transform.position = pos;
        SpriteRenderer sr = buttonObj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 1;
        return buttonObj.AddComponent<EmergencyButton>();
    }

    private static LevelSettings CreateLevelSettings(
        int levelNumber,
        string levelName,
        Color themeColor,
        Sprite cutsceneSprite,
        float botMoveSpeed,
        float killCooldown,
        int tasksPerCrewmate,
        int roomCount,
        Transform[] spawnPoints,
        Transform centralHallPoint)
    {
        GameObject settingsObj = new GameObject("LevelSettings");
        LevelSettings levelSettings = settingsObj.AddComponent<LevelSettings>();
        SerializedObject so = new SerializedObject(levelSettings);
        so.FindProperty("levelNumber").intValue = levelNumber;
        so.FindProperty("levelName").stringValue = levelName;
        so.FindProperty("themeColor").colorValue = themeColor;
        so.FindProperty("cutsceneSprite").objectReferenceValue = cutsceneSprite;
        so.FindProperty("botMoveSpeed").floatValue = botMoveSpeed;
        so.FindProperty("killCooldown").floatValue = killCooldown;
        so.FindProperty("tasksPerCrewmate").intValue = tasksPerCrewmate;
        so.FindProperty("roomCount").intValue = roomCount;
        so.FindProperty("centralHallPoint").objectReferenceValue = centralHallPoint;
        SetObjectArray(so.FindProperty("spawnPoints"), spawnPoints);
        so.ApplyModifiedPropertiesWithoutUndo();
        return levelSettings;
    }

    private static void WireSharedLevelSystems(Scene scene, LevelSettings levelSettings, EmergencyButton emergencyButton)
    {
        EventSystem existingEs = Object.FindObjectOfType<EventSystem>();
        if (existingEs == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            EventSystem es = esObj.AddComponent<EventSystem>();
            es.sendNavigationEvents = false;
            esObj.AddComponent<StandaloneInputModule>();
        }
        else
        {
            existingEs.sendNavigationEvents = false;
        }

        AudioManager audioManager = CreateAudioManager();

        GameObject gameSystemsPrefab = LoadRequired<GameObject>(GameSystemsPrefabPath);
        GameObject gameplayCanvasPrefab = LoadRequired<GameObject>(GameplayCanvasPrefabPath);

        GameObject gameSystemsInstance = (GameObject)PrefabUtility.InstantiatePrefab(gameSystemsPrefab, scene);
        GameObject gameplayCanvasInstance = (GameObject)PrefabUtility.InstantiatePrefab(gameplayCanvasPrefab, scene);

        GameManager gameManager = gameSystemsInstance.GetComponent<GameManager>();
        WinConditionManager winConditionManager = gameSystemsInstance.GetComponent<WinConditionManager>();
        TaskManager taskManager = gameSystemsInstance.GetComponent<TaskManager>();
        KillSystem killSystem = gameSystemsInstance.GetComponent<KillSystem>();
        ReviveSystem reviveSystem = gameSystemsInstance.GetComponent<ReviveSystem>();
        MeetingManager meetingManager = gameSystemsInstance.GetComponent<MeetingManager>();
        VotingManager votingManager = gameSystemsInstance.GetComponent<VotingManager>();
        MatchBootstrap matchBootstrap = gameSystemsInstance.GetComponent<MatchBootstrap>();

        TaskLocation[] taskLocations = Object.FindObjectsOfType<TaskLocation>();
        Waypoint[] waypoints = Object.FindObjectsOfType<Waypoint>();

        GameplayUI gameplayUI = gameplayCanvasInstance.GetComponentInChildren<GameplayUI>(true);
        VotingUI votingUI = gameplayCanvasInstance.GetComponentInChildren<VotingUI>(true);
        PauseMenu pauseMenu = gameplayCanvasInstance.GetComponentInChildren<PauseMenu>(true);
        SettingsUI settingsUI = gameplayCanvasInstance.GetComponentInChildren<SettingsUI>(true);
        GameOverUI gameOverUI = gameplayCanvasInstance.GetComponentInChildren<GameOverUI>(true);
        RoleRevealUI roleRevealUI = gameplayCanvasInstance.GetComponentInChildren<RoleRevealUI>(true);
        CutsceneController cutsceneController = gameplayCanvasInstance.GetComponentInChildren<CutsceneController>(true);

        WiringTask wiringTask = gameplayCanvasInstance.GetComponentInChildren<WiringTask>(true);
        SwipeCardTask swipeCardTask = gameplayCanvasInstance.GetComponentInChildren<SwipeCardTask>(true);
        DownloadTask downloadTask = gameplayCanvasInstance.GetComponentInChildren<DownloadTask>(true);
        CollectTowelsTask towelsTask = gameplayCanvasInstance.GetComponentInChildren<CollectTowelsTask>(true);

        // Main Camera + CameraFollow
        Camera mainCam = Camera.main != null ? Camera.main : Object.FindObjectOfType<Camera>();
        if (mainCam != null)
        {
            CameraFollow camFollow = mainCam.GetComponent<CameraFollow>();
            if (camFollow == null)
            {
                camFollow = mainCam.gameObject.AddComponent<CameraFollow>();
            }
            SerializedObject cfSo = new SerializedObject(camFollow);
            cfSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            cfSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // GameManager -> LevelSettings
        SerializedObject gmSo = new SerializedObject(gameManager);
        gmSo.FindProperty("levelSettings").objectReferenceValue = levelSettings;
        gmSo.ApplyModifiedPropertiesWithoutUndo();

        // MeetingManager -> EmergencyButton & AudioManager
        SerializedObject mmSo = new SerializedObject(meetingManager);
        mmSo.FindProperty("emergencyButton").objectReferenceValue = emergencyButton;
        mmSo.FindProperty("audioManager").objectReferenceValue = audioManager;
        mmSo.ApplyModifiedPropertiesWithoutUndo();

        // KillSystem & ReviveSystem -> AudioManager
        if (killSystem != null)
        {
            SerializedObject ksSo = new SerializedObject(killSystem);
            ksSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            ksSo.ApplyModifiedPropertiesWithoutUndo();
        }

        if (reviveSystem != null)
        {
            SerializedObject rsSo = new SerializedObject(reviveSystem);
            rsSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            rsSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // TaskManager -> 4 Task Panels & AudioManager
        SerializedObject tmSo = new SerializedObject(taskManager);
        tmSo.FindProperty("wiringPanel").objectReferenceValue = wiringTask != null ? wiringTask.gameObject : null;
        tmSo.FindProperty("swipeCardPanel").objectReferenceValue = swipeCardTask != null ? swipeCardTask.gameObject : null;
        tmSo.FindProperty("downloadPanel").objectReferenceValue = downloadTask != null ? downloadTask.gameObject : null;
        tmSo.FindProperty("towelsPanel").objectReferenceValue = towelsTask != null ? towelsTask.gameObject : null;
        tmSo.FindProperty("audioManager").objectReferenceValue = audioManager;
        tmSo.ApplyModifiedPropertiesWithoutUndo();

        // MatchBootstrap
        SerializedObject mbSo = new SerializedObject(matchBootstrap);
        mbSo.FindProperty("levelSettings").objectReferenceValue = levelSettings;
        mbSo.FindProperty("cutsceneController").objectReferenceValue = cutsceneController;
        mbSo.FindProperty("audioManager").objectReferenceValue = audioManager;
        mbSo.FindProperty("emergencyButton").objectReferenceValue = emergencyButton;
        SetObjectArray(mbSo.FindProperty("taskLocations"), taskLocations);
        SetObjectArray(mbSo.FindProperty("roomWaypoints"), waypoints);
        mbSo.ApplyModifiedPropertiesWithoutUndo();

        // GameplayUI
        if (gameplayUI != null)
        {
            SerializedObject guiSo = new SerializedObject(gameplayUI);
            guiSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            guiSo.FindProperty("winConditionManager").objectReferenceValue = winConditionManager;
            guiSo.FindProperty("taskManager").objectReferenceValue = taskManager;
            guiSo.FindProperty("killSystem").objectReferenceValue = killSystem;
            guiSo.FindProperty("reviveSystem").objectReferenceValue = reviveSystem;
            guiSo.FindProperty("meetingManager").objectReferenceValue = meetingManager;
            guiSo.FindProperty("emergencyButton").objectReferenceValue = emergencyButton;
            guiSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            SetObjectArray(guiSo.FindProperty("taskLocations"), taskLocations);
            guiSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // Task Mini-Games
        WireTaskScriptRefs(wiringTask, gameManager, taskManager);
        WireTaskScriptRefs(swipeCardTask, gameManager, taskManager);
        WireTaskScriptRefs(downloadTask, gameManager, taskManager);
        WireTaskScriptRefs(towelsTask, gameManager, taskManager);

        // VotingUI
        if (votingUI != null)
        {
            SerializedObject vuiSo = new SerializedObject(votingUI);
            vuiSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            vuiSo.FindProperty("meetingManager").objectReferenceValue = meetingManager;
            vuiSo.FindProperty("votingManager").objectReferenceValue = votingManager;
            vuiSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            vuiSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // PauseMenu
        if (pauseMenu != null)
        {
            SerializedObject pmSo = new SerializedObject(pauseMenu);
            pmSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            pmSo.FindProperty("settingsUI").objectReferenceValue = settingsUI;
            pmSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            pmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // SettingsUI
        if (settingsUI != null)
        {
            SerializedObject suiSo = new SerializedObject(settingsUI);
            suiSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            suiSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // GameOverUI
        if (gameOverUI != null)
        {
            SerializedObject goSo = new SerializedObject(gameOverUI);
            goSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            goSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            goSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // RoleRevealUI
        if (roleRevealUI != null)
        {
            SerializedObject rrSo = new SerializedObject(roleRevealUI);
            rrSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            rrSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            rrSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // CutsceneController
        if (cutsceneController != null)
        {
            SerializedObject ccSo = new SerializedObject(cutsceneController);
            ccSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            ccSo.FindProperty("levelSettings").objectReferenceValue = levelSettings;
            ccSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            ccSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static AudioManager CreateAudioManager()
    {
        GameObject audioObj = new GameObject("AudioManager");
        AudioSource musicSource = audioObj.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;

        AudioSource sfxSource = audioObj.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;

        AudioSource footstepSource = audioObj.AddComponent<AudioSource>();
        footstepSource.playOnAwake = false;
        footstepSource.loop = true;

        AudioManager am = audioObj.AddComponent<AudioManager>();
        SerializedObject so = new SerializedObject(am);
        so.FindProperty("musicSource").objectReferenceValue = musicSource;
        so.FindProperty("sfxSource").objectReferenceValue = sfxSource;
        so.FindProperty("footstepSource").objectReferenceValue = footstepSource;

        so.FindProperty("menuMusic").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/Music/MenuMusic.wav");
        so.FindProperty("gameplayMusic").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/Music/GameplayAmbient.wav");
        so.FindProperty("meetingMusic").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/Music/MeetingTension.wav");
        so.FindProperty("victoryMusic").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/Music/VictoryMusic.wav");
        so.FindProperty("defeatMusic").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/Music/DefeatMusic.wav");

        so.FindProperty("buttonClickSFX").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/ButtonClick.wav");
        so.FindProperty("footstepSFX").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Footstep.wav");
        so.FindProperty("roleRevealSFX").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/RoleReveal.wav");
        so.FindProperty("killSFX").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Kill.wav");
        so.FindProperty("reviveSFX").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Revive.wav");
        so.FindProperty("reportSFX").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Report.wav");
        so.FindProperty("meetingAlarmSFX").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/EmergencyAlarm.wav");
        so.FindProperty("voteSFX").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Vote.wav");
        so.FindProperty("ejectionSFX").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Eject.wav");
        so.FindProperty("taskCompleteSFX").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/TaskComplete.wav");
        so.FindProperty("levelUnlockSFX").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/LevelUnlock.wav");
        so.FindProperty("cutsceneTransitionSFX").objectReferenceValue = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Transition.wav");
        so.ApplyModifiedPropertiesWithoutUndo();

        return am;
    }

    private static void WireTaskScriptRefs(MonoBehaviour taskScript, GameManager gm, TaskManager tm)
    {
        if (taskScript == null)
        {
            return;
        }

        SerializedObject so = new SerializedObject(taskScript);
        so.FindProperty("gameManager").objectReferenceValue = gm;
        so.FindProperty("taskManager").objectReferenceValue = tm;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    #endregion

    #region Low-Level Helpers

    private static void EnsureFolder(string folder)
    {
        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), folder);
        if (!Directory.Exists(fullPath))
        {
            Directory.CreateDirectory(fullPath);
        }
    }

    private static void SaveSpritePng(string assetPath, Texture2D tex)
    {
        byte[] pngBytes = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);

        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        File.WriteAllBytes(fullPath, pngBytes);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64f;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }

    private static Texture2D CreateTexture(int width, int height, Color fill)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = fill;
        }
        tex.SetPixels(pixels);
        return tex;
    }

    private static T LoadRequired<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            Debug.LogError($"T14AndT15LevelBuilder: Required asset missing at {path}");
        }
        return asset;
    }

    private static GameObject CreateChild(GameObject parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    private static void CreateFloorBlock(GameObject parent, string name, Sprite sprite, Vector2 center, Vector2 size)
    {
        GameObject go = CreateChild(parent, name);
        go.transform.position = new Vector3(center.x, center.y, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -10;
    }

    private static void CreateWallBlock(GameObject parent, string name, Sprite sprite, Vector2 center, Vector2 size)
    {
        GameObject go = CreateChild(parent, name);
        go.layer = WallLayer;
        go.transform.position = new Vector3(center.x, center.y, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 0;

        go.AddComponent<BoxCollider2D>();
    }

    private static void CreateTaskLocation(GameObject parent, string name, TaskType taskType, Vector3 pos, Sprite sprite)
    {
        GameObject go = CreateChild(parent, name);
        go.transform.position = pos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 1;

        TaskLocation tl = go.AddComponent<TaskLocation>();
        SerializedObject so = new SerializedObject(tl);
        so.FindProperty("taskType").enumValueIndex = (int)taskType;
        so.FindProperty("interactionPoint").objectReferenceValue = go.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Waypoint CreateWaypoint(
        GameObject parent,
        string name,
        string roomName,
        bool isHallPoint,
        Vector3 pos,
        Waypoint[] orderedPath)
    {
        GameObject go = CreateChild(parent, name);
        go.transform.position = pos;

        Waypoint wp = go.AddComponent<Waypoint>();
        SerializedObject so = new SerializedObject(wp);
        so.FindProperty("roomName").stringValue = roomName;
        so.FindProperty("isHallPoint").boolValue = isHallPoint;
        if (orderedPath != null)
        {
            SetObjectArray(so.FindProperty("orderedPathFromHall"), orderedPath);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return wp;
    }

    private static void CreateRoomWaypoint(GameObject parent, string name, string roomName, Vector3 pos, Waypoint hallDoor)
    {
        GameObject go = CreateChild(parent, name);
        go.transform.position = pos;

        Waypoint wp = go.AddComponent<Waypoint>();
        SerializedObject so = new SerializedObject(wp);
        so.FindProperty("roomName").stringValue = roomName;
        so.FindProperty("isHallPoint").boolValue = false;
        SetObjectArray(so.FindProperty("orderedPathFromHall"), new[] { hallDoor, wp });
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjectArray<T>(SerializedProperty arrayProp, T[] items) where T : Object
    {
        if (arrayProp == null)
        {
            return;
        }

        if (items == null)
        {
            arrayProp.arraySize = 0;
            return;
        }

        arrayProp.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }

    private static Color Hex(string hex, float alpha = 1f)
    {
        Color c;
        if (ColorUtility.TryParseHtmlString(hex, out c))
        {
            c.a = alpha;
            return c;
        }
        return Color.white;
    }

    #endregion
}
