using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NewHelicopter
{
    public class InfiniteMap : MonoBehaviour
    {
        [Header("Player")]
        [Tooltip("Transform that is followed. When empty, the active helicopter is found automatically.")]
        public Transform player;

        [Header("Ground")]
        public Material groundMaterial;
        [Tooltip("Layer used by the helicopter ground raycast (4 is the ground layer of this project).")]
        public int groundLayer = 4;
        [Tooltip("Height of the original ground surface.")]
        public float groundY = 0f;
        [Tooltip("Size of the ground plane that follows the player.")]
        public float groundSize = 4000f;
        [Tooltip("Small drop so the generated plane never fights with the original 420x420 ground.")]
        public float groundOffset = 0.05f;

        [Header("Low poly terrain")]
        [Tooltip("Low poly hill prefab scattered over the repeated tiles (same pack as the trees).")]
        public GameObject hillPrefab;
        [Tooltip("Green material for the hill (the second slot of the hill mesh). When empty, all hills stay grey.")]
        public Material hillGreenMaterial;
        [Range(0f, 1f)]
        [Tooltip("Chance that a scattered hill uses the green material instead of the grey one.")]
        public float hillGreenChance = 0.5f;
        [Tooltip("How many hills are placed in every repeated tile (a random hill is added or skipped per tile).")]
        public int hillsPerTile = 2;
        [Tooltip("Lowest hill height in meters.")]
        public float hillHeightMin = 25f;
        [Tooltip("Highest hill height in meters.")]
        public float hillHeightMax = 60f;
        [Tooltip("Keeps hills away from the tile borders so they never pop in.")]
        public float hillMargin = 45f;
        [Tooltip("Minimum distance between two hills in the same tile, so they never overlap.")]
        public float hillSpacing = 70f;

        [Header("Repeated island")]
        [Tooltip("Scene objects whose children are the hand-made decorations that get repeated.")]
        public string[] decorRoots = { "Trees", "Rocks", "TreeStumps" };
        [Tooltip("Distance between two copies of the island in meters (the island is 420 m wide).")]
        public float tileSize = 420f;
        [Tooltip("How many copies are kept around the player in every direction.")]
        public int tilesAround = 2;
        [Range(0.05f, 1f)]
        [Tooltip("Fraction of the island decorations used in every copy. Lower is lighter to render.")]
        public float fill = 0.4f;
        [Tooltip("Maximum random yaw in degrees added to every copied prop.")]
        public float rotationJitter = 360f;
        [Tooltip("Random size variation of every copied prop.")]
        public float scaleJitter = 0.15f;
        [Tooltip("How many props are copied per frame, so streaming stays smooth.")]
        public int propsPerFrame = 100;

        private struct PropSource
        {
            public Transform transform;
            public Vector3 position;
            public Quaternion rotation;
            public Vector3 scale;
            public float bottomOffset;
        }

        private struct PropSpawn
        {
            public Transform source;
            public GameObject prefab;
            public bool green;
            public Vector3 position;
            public Quaternion rotation;
            public Vector3 scale;
        }

        private class TileJob
        {
            public long key;
            public Vector2Int tile;
            public readonly List<PropSpawn> spawns = new List<PropSpawn>();
            public readonly List<GameObject> created = new List<GameObject>();
            public int next;
        }

        private Transform ground;
        private Transform propsRoot;

        private bool hasHill;
        private float hillBottom;
        private float hillHeight;

        private readonly List<PropSource> sources = new List<PropSource>();
        private readonly Dictionary<long, List<GameObject>> loadedTiles =
            new Dictionary<long, List<GameObject>>();
        private readonly HashSet<long> scheduledTiles = new HashSet<long>();
        private readonly Queue<TileJob> pendingTiles = new Queue<TileJob>();

        private Vector2Int currentTile = new Vector2Int(int.MinValue, int.MinValue);
        private bool warnedAboutMissingDecor;

        private void Start()
        {
            if (player == null)
                player = FindPlayer();

            CreateGround();
            CreatePropsRoot();
            CollectSources();
            MeasureHillPrefab();

            if (player != null)
            {
                currentTile = WorldToTile(player.position);
                RefreshTiles();
            }
        }

        private void Update()
        {
            if (player == null)
            {
                player = FindPlayer();
                if (player == null)
                    return;
            }

            Vector2Int tile = WorldToTile(player.position);
            if (tile != currentTile)
            {
                currentTile = tile;
                RefreshTiles();
            }

            ProcessPendingTiles();
        }

        private void LateUpdate()
        {
            if (player == null || ground == null)
                return;

            ground.position = new Vector3(player.position.x, groundY - groundOffset, player.position.z);
        }

        private void CreateGround()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "Infinite Map Ground";
            go.layer = groundLayer;

            ground = go.transform;
            ground.localScale = new Vector3(groundSize / 10f, 1f, groundSize / 10f);
            ground.position = new Vector3(
                player != null ? player.position.x : 0f,
                groundY - groundOffset,
                player != null ? player.position.z : 0f);

            var meshRenderer = go.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                Material material = ResolveGroundMaterial();
                if (material != null)
                    meshRenderer.sharedMaterial = material;
                meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private Material ResolveGroundMaterial()
        {
            if (groundMaterial != null)
                return groundMaterial;

            GameObject islandGround = GameObject.Find("ground");
            if (islandGround != null)
            {
                MeshRenderer renderer = islandGround.GetComponent<MeshRenderer>();
                if (renderer != null && renderer.sharedMaterial != null)
                    return renderer.sharedMaterial;
            }

            return null;
        }

        private void CreatePropsRoot()
        {
            var root = new GameObject("Infinite Map Props");
            root.transform.SetParent(transform, false);
            propsRoot = root.transform;
        }

        private void CollectSources()
        {
            sources.Clear();

            if (decorRoots != null)
            {
                for (int i = 0; i < decorRoots.Length; i++)
                {
                    string rootName = decorRoots[i];
                    if (string.IsNullOrEmpty(rootName))
                        continue;

                    GameObject root = GameObject.Find(rootName);
                    if (root == null)
                        continue;

                    Transform rootTransform = root.transform;
                    for (int c = 0; c < rootTransform.childCount; c++)
                    {
                        Transform child = rootTransform.GetChild(c);
                        if (child == null)
                            continue;

                        sources.Add(new PropSource
                        {
                            transform = child,
                            position = child.position,
                            rotation = child.rotation,
                            scale = child.lossyScale,
                            bottomOffset = MeasureBottomOffset(child)
                        });
                    }
                }
            }

            if (sources.Count == 0 && !warnedAboutMissingDecor)
            {
                warnedAboutMissingDecor = true;
                Debug.LogWarning(
                    "InfiniteMap: no decorations were found. Check the decor root names (" +
                    string.Join(", ", decorRoots) + ").");
            }
        }

        private static float MeasureBottomOffset(Transform target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return 0f;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            return bounds.min.y - target.position.y;
        }

        private void MeasureHillPrefab()
        {
            hasHill = false;
            if (hillPrefab == null)
            {
                Debug.LogWarning("InfiniteMap: no hill prefab assigned, so no hills will be scattered.");
                return;
            }

            GameObject probe = Instantiate(hillPrefab);
            probe.transform.position = new Vector3(0f, -10000f, 0f);
            Renderer[] renderers = probe.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);

                hillBottom = bounds.min.y - probe.transform.position.y;
                hillHeight = bounds.size.y;
                hasHill = hillHeight > 0.01f;
            }

            Destroy(probe);
        }

        private void RefreshTiles()
        {
            RemoveFarTiles();

            for (int x = -tilesAround; x <= tilesAround; x++)
            {
                for (int z = -tilesAround; z <= tilesAround; z++)
                {
                    var tile = new Vector2Int(currentTile.x + x, currentTile.y + z);
                    if (tile.x == 0 && tile.y == 0)
                        continue;

                    long key = TileKey(tile);
                    if (loadedTiles.ContainsKey(key) || scheduledTiles.Contains(key))
                        continue;

                    scheduledTiles.Add(key);
                    pendingTiles.Enqueue(BuildTileJob(tile));
                }
            }
        }

        private TileJob BuildTileJob(Vector2Int tile)
        {
            var job = new TileJob
            {
                key = TileKey(tile),
                tile = tile
            };

            var random = new System.Random(HashTile(tile.x, tile.y));

            float tileYaw = random.Next(4) * 90f;
            Quaternion tileRotation = Quaternion.Euler(0f, tileYaw, 0f);
            Vector3 tileCenter = new Vector3(tile.x * tileSize, 0f, tile.y * tileSize);

            for (int i = 0; i < sources.Count; i++)
            {
                PropSource source = sources[i];
                if (random.NextDouble() > fill)
                    continue;

                var offset = new Vector3(source.position.x, 0f, source.position.z);
                Vector3 rotated = tileRotation * offset;
                float yaw = tileYaw + (float)random.NextDouble() * rotationJitter;
                float scale = 1f + ((float)random.NextDouble() * 2f - 1f) * scaleJitter;

                job.spawns.Add(new PropSpawn
                {
                    source = source.transform,
                    position = new Vector3(
                        tileCenter.x + rotated.x,
                        groundY - groundOffset - source.bottomOffset * scale,
                        tileCenter.z + rotated.z),
                    rotation = Quaternion.Euler(0f, yaw, 0f) * source.rotation,
                    scale = source.scale * scale
                });
            }

            if (hasHill && hillsPerTile > 0)
            {
                float limit = Mathf.Max(0f, tileSize * 0.5f - hillMargin);
                int target = Mathf.Max(0, hillsPerTile + random.Next(-1, 2));
                var placed = new List<Vector2>(target);
                int attempts = 0;
                int maxAttempts = Mathf.Max(8, target * 12);

                while (placed.Count < target && attempts < maxAttempts)
                {
                    attempts++;

                    float angle = (float)random.NextDouble() * 360f;
                    float radius = limit * Mathf.Lerp(0.5f, 1f, (float)random.NextDouble());
                    float radians = angle * Mathf.Deg2Rad;
                    var offset = new Vector2(Mathf.Cos(radians) * radius, Mathf.Sin(radians) * radius);

                    bool tooClose = false;
                    for (int p = 0; p < placed.Count; p++)
                    {
                        if (Vector2.Distance(placed[p], offset) < hillSpacing)
                        {
                            tooClose = true;
                            break;
                        }
                    }

                    if (tooClose)
                        continue;

                    placed.Add(offset);

                    float targetHeight = Mathf.Lerp(
                        hillHeightMin, hillHeightMax, (float)random.NextDouble());
                    float scale = targetHeight / hillHeight;
                    bool green = hillGreenMaterial != null && random.NextDouble() < hillGreenChance;

                    job.spawns.Add(new PropSpawn
                    {
                        prefab = hillPrefab,
                        green = green,
                        position = new Vector3(
                            tileCenter.x + offset.x,
                            groundY - groundOffset - hillBottom * scale,
                            tileCenter.z + offset.y),
                        rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f),
                        scale = Vector3.one * scale
                    });
                }
            }

            return job;
        }

        private void ProcessPendingTiles()
        {
            int budget = Mathf.Max(1, propsPerFrame);

            while (budget > 0 && pendingTiles.Count > 0)
            {
                TileJob job = pendingTiles.Peek();

                if (!IsTileInRange(job.tile))
                {
                    DestroyTileJob(job);
                    pendingTiles.Dequeue();
                    continue;
                }

                while (budget > 0 && job.next < job.spawns.Count)
                {
                    SpawnProp(job.spawns[job.next], job);
                    job.next++;
                    budget--;
                }

                if (job.next >= job.spawns.Count)
                {
                    scheduledTiles.Remove(job.key);
                    loadedTiles[job.key] = job.created;
                    pendingTiles.Dequeue();
                }
                else
                {
                    break;
                }
            }
        }

        private void SpawnProp(PropSpawn spawn, TileJob job)
        {
            GameObject prefab = spawn.prefab != null
                ? spawn.prefab
                : (spawn.source != null ? spawn.source.gameObject : null);
            if (prefab == null)
                return;

            GameObject instance = Instantiate(
                prefab,
                spawn.position,
                spawn.rotation,
                propsRoot);

            instance.name = spawn.source != null ? spawn.source.name : prefab.name;
            instance.transform.localScale = spawn.scale;

            if (spawn.prefab != null)
            {
                instance.layer = groundLayer;

                if (spawn.green)
                {
                    instance.name += " (green)";
                    ApplyGreenMaterial(instance);
                }
            }

            job.created.Add(instance);
        }

        private void ApplyGreenMaterial(GameObject instance)
        {
            if (hillGreenMaterial == null)
                return;

            MeshRenderer[] renderers = instance.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].sharedMaterials;
                if (materials.Length < 2)
                    continue;

                var swapped = new Material[materials.Length];
                System.Array.Copy(materials, swapped, materials.Length);
                swapped[1] = hillGreenMaterial;
                renderers[i].sharedMaterials = swapped;
            }
        }

        private void RemoveFarTiles()
        {
            List<long> stale = null;

            foreach (var pair in loadedTiles)
            {
                if (IsTileInRange(TileFromKey(pair.Key)))
                    continue;

                if (stale == null)
                    stale = new List<long>();
                stale.Add(pair.Key);
            }

            if (stale == null)
                return;

            for (int i = 0; i < stale.Count; i++)
            {
                List<GameObject> instances = loadedTiles[stale[i]];
                DestroyInstances(instances);
                loadedTiles.Remove(stale[i]);
            }
        }

        private void DestroyTileJob(TileJob job)
        {
            scheduledTiles.Remove(job.key);
            DestroyInstances(job.created);
            job.created.Clear();
        }

        private static void DestroyInstances(List<GameObject> instances)
        {
            for (int i = 0; i < instances.Count; i++)
            {
                if (instances[i] != null)
                    Destroy(instances[i]);
            }
        }

        private bool IsTileInRange(Vector2Int tile)
        {
            return Mathf.Abs(tile.x - currentTile.x) <= tilesAround &&
                   Mathf.Abs(tile.y - currentTile.y) <= tilesAround;
        }

        private Vector2Int WorldToTile(Vector3 position)
        {
            return new Vector2Int(
                Mathf.RoundToInt(position.x / tileSize),
                Mathf.RoundToInt(position.z / tileSize));
        }

        private static long TileKey(Vector2Int tile)
        {
            return ((long)tile.x << 32) ^ (uint)tile.y;
        }

        private static Vector2Int TileFromKey(long key)
        {
            return new Vector2Int((int)(key >> 32), (int)(key & 0xffffffff));
        }

        private static int HashTile(int tileX, int tileY)
        {
            unchecked
            {
                return tileX * 73856093 ^ tileY * 19349663 ^ 83492791;
            }
        }

        private static Transform FindPlayer()
        {
            HelicopterController[] controllers = FindObjectsOfType<HelicopterController>();
            for (int i = 0; i < controllers.Length; i++)
            {
                HelicopterController controller = controllers[i];
                if (controller == null || !controller.isActiveAndEnabled)
                    continue;

                Rigidbody body = controller.GetComponent<Rigidbody>();
                if (body != null && !body.isKinematic)
                    return controller.transform;
            }

            if (Camera.main != null)
                return Camera.main.transform;

            return null;
        }

        private void OnDestroy()
        {
            if (ground != null)
                Destroy(ground.gameObject);

            if (propsRoot != null)
                Destroy(propsRoot.gameObject);
        }
    }
}
