using System;
using System.Collections.Generic;
using UnityEngine;
using RogueDice.Core;

namespace RogueDice.Dungeon
{
    /// <summary>
    /// Generates procedural dungeon floors using simple room-based layout.
    /// Spawns encounter triggers, shop rooms, and exit stairs.
    /// </summary>
    public class DungeonManager : MonoBehaviour
    {
        [Header("Floor Generation")]
        [SerializeField] private int roomsPerFloor = 6;
        [SerializeField] private float roomWidth = 12f;
        [SerializeField] private float roomHeight = 10f;
        [SerializeField] private float corridorWidth = 3f;

        [Header("Prefabs (assign in Inspector)")]
        [SerializeField] private GameObject floorTilePrefab;
        [SerializeField] private GameObject wallTilePrefab;
        [SerializeField] private GameObject doorPrefab;
        [SerializeField] private GameObject exitStairsPrefab;
        [SerializeField] private GameObject enemyEncounterPrefab;
        [SerializeField] private GameObject shopTriggerPrefab;
        [SerializeField] private GameObject playerPrefab;

        // Runtime
        private Transform dungeonParent;
        private GameObject playerInstance;

        public event Action<int> OnFloorGenerated;

        // ──────────────────────────────────────────────────────────
        // Public API
        // ──────────────────────────────────────────────────────────

        /// <summary>Generate a new floor layout and spawn the player.</summary>
        public void GenerateFloor(int floorNumber)
        {
            ClearFloor();
            CreateDungeonParent();

            var rooms = GenerateRoomLayout(floorNumber);
            BuildRooms(rooms);
            PlaceEncounters(rooms, floorNumber);
            SpawnPlayer(rooms[0]);

            OnFloorGenerated?.Invoke(floorNumber);
        }

        public void ClearFloor()
        {
            if (dungeonParent != null)
                Destroy(dungeonParent.gameObject);
        }

        // ──────────────────────────────────────────────────────────
        // Room layout generation
        // ──────────────────────────────────────────────────────────

        struct Room
        {
            public Vector2 center;
            public Vector2 size;
            public RoomType type;
        }

        enum RoomType { Start, Combat, Shop, Boss, Exit }

        List<Room> GenerateRoomLayout(int floorNumber)
        {
            var rooms = new List<Room>();
            int count = roomsPerFloor + Mathf.FloorToInt(floorNumber * 0.5f);
            bool isBossFloor = floorNumber % 3 == 0;

            // Generate rooms in a winding path
            Vector2 pos = Vector2.zero;
            Direction lastDir = Direction.Right;

            for (int i = 0; i < count; i++)
            {
                RoomType type;
                if (i == 0)
                    type = RoomType.Start;
                else if (i == count - 1)
                    type = isBossFloor ? RoomType.Boss : RoomType.Exit;
                else if (i == count / 2 && !isBossFloor)
                    type = RoomType.Shop;
                else
                    type = RoomType.Combat;

                float w = roomWidth + UnityEngine.Random.Range(-2f, 2f);
                float h = roomHeight + UnityEngine.Random.Range(-2f, 2f);

                rooms.Add(new Room
                {
                    center = pos,
                    size = new Vector2(w, h),
                    type = type
                });

                // Pick next direction (avoid backtracking)
                Direction dir = PickDirection(lastDir);
                lastDir = dir;

                switch (dir)
                {
                    case Direction.Right: pos += new Vector2(w + corridorWidth, 0); break;
                    case Direction.Up:    pos += new Vector2(0, h + corridorWidth); break;
                    case Direction.Down:  pos += new Vector2(0, -(h + corridorWidth)); break;
                }
            }

            return rooms;
        }

        enum Direction { Right, Up, Down }

        Direction PickDirection(Direction last)
        {
            float r = UnityEngine.Random.value;
            // Bias towards continuing right, occasionally go up/down
            if (r < 0.55f) return Direction.Right;
            if (r < 0.775f) return Direction.Up;
            return Direction.Down;
        }

        // ──────────────────────────────────────────────────────────
        // Room building (tiles & walls)
        // ──────────────────────────────────────────────────────────

        void CreateDungeonParent()
        {
            var go = new GameObject("Dungeon");
            dungeonParent = go.transform;
        }

        void BuildRooms(List<Room> rooms)
        {
            for (int i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                BuildRoom(room);

                // Connect to next room with corridor
                if (i < rooms.Count - 1)
                    BuildCorridor(room.center, rooms[i + 1].center);
            }
        }

        void BuildRoom(Room room)
        {
            // Floor
            var floor = CreateQuad(
                $"Room_Floor",
                room.center,
                room.size,
                new Color(0.15f, 0.12f, 0.1f)
            );
            floor.transform.SetParent(dungeonParent);

            // Walls (4 edges)
            float wallThickness = 0.5f;
            Color wallColor = GetWallColor(room.type);

            // Top wall
            CreateWall(room.center + new Vector2(0, room.size.y / 2),
                new Vector2(room.size.x + wallThickness, wallThickness), wallColor);
            // Bottom wall
            CreateWall(room.center - new Vector2(0, room.size.y / 2),
                new Vector2(room.size.x + wallThickness, wallThickness), wallColor);
            // Left wall
            CreateWall(room.center - new Vector2(room.size.x / 2, 0),
                new Vector2(wallThickness, room.size.y + wallThickness), wallColor);
            // Right wall
            CreateWall(room.center + new Vector2(room.size.x / 2, 0),
                new Vector2(wallThickness, room.size.y + wallThickness), wallColor);
        }

        Color GetWallColor(RoomType type)
        {
            return type switch
            {
                RoomType.Boss => new Color(0.5f, 0.1f, 0.1f),
                RoomType.Shop => new Color(0.2f, 0.4f, 0.2f),
                RoomType.Start => new Color(0.2f, 0.2f, 0.4f),
                _ => new Color(0.3f, 0.25f, 0.2f)
            };
        }

        void BuildCorridor(Vector2 from, Vector2 to)
        {
            Vector2 mid = (from + to) * 0.5f;
            Vector2 size = new Vector2(
                Mathf.Abs(to.x - from.x) + corridorWidth,
                Mathf.Max(corridorWidth, Mathf.Abs(to.y - from.y) + corridorWidth)
            );

            if (Mathf.Abs(to.y - from.y) > 0.1f && Mathf.Abs(to.x - from.x) > 0.1f)
            {
                // L-shaped corridor: horizontal then vertical
                Vector2 corner = new Vector2(to.x, from.y);
                var h = CreateQuad("Corridor_H", (from + corner) * 0.5f,
                    new Vector2(Mathf.Abs(corner.x - from.x) + corridorWidth, corridorWidth),
                    new Color(0.12f, 0.1f, 0.08f));
                h.transform.SetParent(dungeonParent);

                var v = CreateQuad("Corridor_V", (corner + to) * 0.5f,
                    new Vector2(corridorWidth, Mathf.Abs(to.y - corner.y) + corridorWidth),
                    new Color(0.12f, 0.1f, 0.08f));
                v.transform.SetParent(dungeonParent);
            }
            else
            {
                var corridor = CreateQuad("Corridor", mid, size, new Color(0.12f, 0.1f, 0.08f));
                corridor.transform.SetParent(dungeonParent);
            }
        }

        // ──────────────────────────────────────────────────────────
        // Encounter / trigger placement
        // ──────────────────────────────────────────────────────────

        void PlaceEncounters(List<Room> rooms, int floorNumber)
        {
            foreach (var room in rooms)
            {
                switch (room.type)
                {
                    case RoomType.Combat:
                        PlaceTrigger(room.center, "EnemyEncounter", enemyEncounterPrefab);
                        break;
                    case RoomType.Shop:
                        PlaceTrigger(room.center, "ShopTrigger", shopTriggerPrefab);
                        break;
                    case RoomType.Boss:
                        PlaceTrigger(room.center, "BossEncounter", enemyEncounterPrefab);
                        break;
                    case RoomType.Exit:
                        PlaceTrigger(room.center, "ExitStairs", exitStairsPrefab);
                        break;
                }
            }
        }

        void PlaceTrigger(Vector2 position, string name, GameObject prefab)
        {
            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, position, Quaternion.identity, dungeonParent);
            }
            else
            {
                // Placeholder: colored circle
                go = new GameObject(name);
                go.transform.position = new Vector3(position.x, position.y, 0);
                go.transform.SetParent(dungeonParent);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.color = name switch
                {
                    "EnemyEncounter" => Color.red,
                    "BossEncounter" => new Color(1f, 0.2f, 0f),
                    "ShopTrigger" => Color.green,
                    "ExitStairs" => Color.yellow,
                    _ => Color.white
                };
                go.transform.localScale = Vector3.one * 1.5f;
            }

            // Add trigger collider
            var col = go.GetComponent<CircleCollider2D>();
            if (col == null)
                col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 1.5f;

            // Add encounter handler
            var handler = go.AddComponent<EncounterTrigger>();
            handler.encounterType = name;
        }

        // ──────────────────────────────────────────────────────────
        // Player spawning
        // ──────────────────────────────────────────────────────────

        void SpawnPlayer(Room startRoom)
        {
            Vector3 spawnPos = new Vector3(startRoom.center.x, startRoom.center.y, 0);

            if (playerInstance == null)
            {
                if (playerPrefab != null)
                    playerInstance = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
                else
                {
                    // Placeholder player
                    playerInstance = new GameObject("Player");
                    var sr = playerInstance.AddComponent<SpriteRenderer>();
                    sr.color = Color.cyan;
                    playerInstance.transform.localScale = Vector3.one * 0.8f;
                    playerInstance.AddComponent<Rigidbody2D>();
                    playerInstance.AddComponent<Player.PlayerController>();

                    var col = playerInstance.AddComponent<CircleCollider2D>();
                    col.radius = 0.4f;
                }
            }

            playerInstance.transform.position = spawnPos;

            // Center camera on player
            if (Camera.main != null)
                Camera.main.transform.position = new Vector3(spawnPos.x, spawnPos.y, -10f);
        }

        // ──────────────────────────────────────────────────────────
        // Geometry helpers
        // ──────────────────────────────────────────────────────────

        GameObject CreateQuad(string name, Vector2 center, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(center.x, center.y, 0.1f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CreateWhitePixelSprite();
            sr.color = color;
            sr.sortingOrder = -10;

            return go;
        }

        void CreateWall(Vector2 center, Vector2 size, Color color)
        {
            var go = CreateQuad("Wall", center, size, color);
            go.transform.SetParent(dungeonParent);

            var col = go.AddComponent<BoxCollider2D>();
            // Collider size is (1,1) because we're scaling the transform
        }

        // Cached 1x1 white pixel sprite
        private static Sprite _whitePixel;
        static Sprite CreateWhitePixelSprite()
        {
            if (_whitePixel != null) return _whitePixel;
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _whitePixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
            return _whitePixel;
        }
    }
}
