using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace DungeonOfDoom
{
    /// <summary>
    /// Builds randomized chunk-based side-scroller stages across 3 outdoor biomes (Stages 1-6) and Dungeon (Stage 7).
    /// </summary>
    public class ProceduralLevelGenerator : MonoBehaviour
    {
        [Header("Biomes")]
        [SerializeField] private BiomeTheme[] outdoorBiomes;
        [SerializeField] private BiomeTheme dungeonBiome;

        [Header("Scene Tilemaps & Colliders")]
        [SerializeField] private Tilemap groundMap;
        [SerializeField] private Tilemap backgroundMap;
        [SerializeField] private TilemapCollider2D tilemapCollider;
        [SerializeField] private CompositeCollider2D compositeCollider;

        [Header("Core & Hazard Prefabs")]
        [SerializeField] private GameObject fireWallPrefab;
        [SerializeField] private GameObject killZonePrefab;
        [SerializeField] private GameObject spikePrefab;
        [SerializeField] private GameObject arrowTrapPrefab;
        [SerializeField] private GameObject destructiblePrefab;
        [SerializeField] private GameObject gravityUpPrefab;
        [SerializeField] private GameObject gravityDownPrefab;
        [SerializeField] private GameObject mimicPrefab;

        [Header("Pickups & Level End")]
        [SerializeField] private GameObject healthPickupPrefab;
        [SerializeField] private GameObject invinciblePickupPrefab;
        [SerializeField] private GameObject shotgunPickupPrefab;
        [SerializeField] private GameObject cannonPickupPrefab;
        [SerializeField] private GameObject stopTriggerPrefab;
        [SerializeField] private GameObject exitDoorPrefab;

        private Transform _enemiesRoot;
        private Transform _hazardsRoot;
        private Transform _pickupsRoot;
        private Transform _levelEndRoot;
        private Transform _propsRoot;

        private void Start()
        {
            GenerateActiveStage();
        }

        public void GenerateActiveStage()
        {
            var run = RunProgressManager.EnsureInstance();
            BiomeTheme theme = ResolveTheme(run.CurrentBiome);
            if (theme == null)
            {
                Debug.LogError($"[{nameof(ProceduralLevelGenerator)}] No BiomeTheme available.");
                return;
            }

            ApplyAtmosphere(theme);
            AudioManager.Instance?.PlayBiomeAudio(theme.biomeId);
            ClearPreviousObjects();
            CreateContainers();

            var player = GameObject.FindWithTag("Player");
            bool hasShotgun = HasWeaponId(run.SavedWeapons, "shotgun");
            bool hasCannon = HasWeaponId(run.SavedWeapons, "cannon");

            int stage = Mathf.Clamp(run.CurrentStage, 1, RunProgressManager.BossStageNumber);
            int middleCount = Mathf.Clamp(3 + stage / 2, 4, 7);

            // Start chunk (0..13)
            PaintPlatform(0, 13, -3, 0, theme);
            if (player != null)
            {
                player.transform.position = new Vector3(2f, 1.5f, 0f);
                if (player.TryGetComponent(out PlayerMotor motor))
                {
                    motor.SetGravityDirection(1);
                }
            }

            if (!hasShotgun && shotgunPickupPrefab != null)
            {
                PaintPlatform(7, 11, 3, 3, theme);
                Instantiate(shotgunPickupPrefab, new Vector3(9.5f, 4.8f, 0f), Quaternion.identity, _pickupsRoot);
            }

            int cursorX = 14;
            int lastChunkType = -1;
            bool spawnedCannonPickup = false;
            bool spawnedGravityCorridor = false;

            for (int c = 0; c < middleCount; c++)
            {
                int chunkType = PickNextChunkType(lastChunkType, c == middleCount - 1);
                if (!spawnedGravityCorridor && c == middleCount - 1)
                {
                    chunkType = 3;
                }
                lastChunkType = chunkType;

                switch (chunkType)
                {
                    case 0:
                        cursorX = BuildSteppedSkirmish(cursorX, theme, stage);
                        break;
                    case 1:
                        cursorX = BuildDashPit(cursorX, theme, stage);
                        break;
                    case 2:
                        cursorX = BuildCrackedGate(cursorX, theme, stage, !hasCannon && !spawnedCannonPickup);
                        spawnedCannonPickup = true;
                        break;
                    case 3:
                        spawnedGravityCorridor = true;
                        cursorX = BuildGravityCorridor(cursorX, theme, stage);
                        break;
                    case 4:
                        cursorX = BuildMimicAmbush(cursorX, theme, stage);
                        break;
                    default:
                        cursorX = BuildDualPathGauntlet(cursorX, theme, stage);
                        break;
                }
            }

            // End chunk (14 tiles wide)
            PaintPlatform(cursorX, cursorX + 13, -3, 1, theme);
            PaintSolidRect(cursorX + 14, cursorX + 16, -4, 15, theme); // Right wall
            PaintSolidRect(-3, -1, -4, 15, theme); // Left wall

            if (theme.fillBackgroundTiles && theme.backgroundTile != null && backgroundMap != null)
            {
                for (int y = -8; y <= 16; y++)
                    for (int x = -14; x <= cursorX + 18; x++)
                        backgroundMap.SetTile(new Vector3Int(x, y, 0), theme.backgroundTile);
            }

            FlushTilemapColliders();

            // FireWall & KillZone
            FireWallController fwCtrl = null;
            if (fireWallPrefab != null)
            {
                var fwGo = Instantiate(fireWallPrefab, new Vector3(-9f, 4f, 0f), Quaternion.identity);
                fwGo.name = "FireWall";
                fwCtrl = fwGo.GetComponent<FireWallController>();
                if (fwCtrl != null && player != null)
                {
                    // Gentle speed increase across stages 1..6
                    fwCtrl.ConfigurePacing(player.transform, 2.4f + (stage - 1) * 0.22f, 5.8f + (stage - 1) * 0.25f, 2.6f);
                }
            }

            if (killZonePrefab != null)
            {
                var kz = Instantiate(killZonePrefab, new Vector3((cursorX + 14) * 0.5f, -7f, 0f), Quaternion.identity);
                kz.name = "KillZone";
                kz.transform.localScale = new Vector3(cursorX + 44f, 2f, 1f);
            }

            if (stopTriggerPrefab != null)
            {
                var stopGo = Instantiate(stopTriggerPrefab, new Vector3(cursorX + 3.5f, 5f, 0f), Quaternion.identity, _levelEndRoot);
                if (stopGo.TryGetComponent(out FireWallStopTrigger trigger))
                {
                    trigger.SetFireWall(fwCtrl);
                }
            }

            if (exitDoorPrefab != null)
            {
                Instantiate(exitDoorPrefab, new Vector3(cursorX + 10f, 3.5f, 0f), Quaternion.identity, _levelEndRoot);
            }

            RestoreRunStateToPlayerAndUI(player, run, theme);
        }

        private int BuildSteppedSkirmish(int x, BiomeTheme theme, int stage)
        {
            const int w = 22;
            PaintPlatform(x, x + w - 1, -3, 0, theme);
            PaintPlatform(x + 5, x + 9, 2, 2, theme);
            PaintPlatform(x + 12, x + 17, 4, 4, theme);

            PlacePropsOnSpan(theme, x + 1, x + 4, 1);
            PlacePropsOnSpan(theme, x + 18, x + 20, 1);

            if (spikePrefab != null)
            {
                Instantiate(spikePrefab, new Vector3(x + 10.5f, 1.5f, 0f), Quaternion.identity, _hazardsRoot);
            }

            SpawnBiomeEnemy(theme, new Vector3(x + 13f, 1.5f, 0f));
            SpawnBiomeEnemy(theme, new Vector3(x + 15f, 5.5f, 0f));
            if (stage >= 2)
            {
                SpawnBiomeEnemy(theme, new Vector3(x + 19f, 1.5f, 0f));
            }

            return x + w;
        }

        private int BuildDashPit(int x, BiomeTheme theme, int stage)
        {
            const int w = 20;
            PaintPlatform(x, x + 5, -3, 0, theme);
            // Pit at x+6 .. x+9 (4 tiles wide)
            PaintPlatform(x + 10, x + w - 1, -3, 1, theme);
            PaintPlatform(x + 13, x + 16, 4, 4, theme);

            PlacePropsOnSpan(theme, x + 1, x + 4, 1);
            PlacePropsOnSpan(theme, x + 17, x + 19, 2);

            SpawnBiomeEnemy(theme, new Vector3(x + 15f, 2.5f, 0f));
            if (stage >= 3)
            {
                SpawnBiomeEnemy(theme, new Vector3(x + 18f, 2.5f, 0f));
            }

            if (healthPickupPrefab != null && Random.value < 0.65f)
            {
                Instantiate(healthPickupPrefab, new Vector3(x + 14.5f, 5.8f, 0f), Quaternion.identity, _pickupsRoot);
            }

            return x + w;
        }

        private int BuildCrackedGate(int x, BiomeTheme theme, int stage, bool dropCannon)
        {
            const int w = 22;
            PaintPlatform(x, x + w - 1, -3, 0, theme);
            PaintSolidRect(x + 4, x + 18, 9, 10, theme); // Overhead ceiling for traps
            PaintSolidRect(x + 11, x + 11, 3, 8, theme); // Solid pillar above destructible blocks

            if (dropCannon && cannonPickupPrefab != null)
            {
                PaintPlatform(x + 3, x + 6, 3, 3, theme);
                Instantiate(cannonPickupPrefab, new Vector3(x + 5f, 4.8f, 0f), Quaternion.identity, _pickupsRoot);
            }

            if (destructiblePrefab != null)
            {
                Instantiate(destructiblePrefab, new Vector3(x + 11.5f, 1.5f, 0f), Quaternion.identity, _hazardsRoot);
                Instantiate(destructiblePrefab, new Vector3(x + 11.5f, 2.5f, 0f), Quaternion.identity, _hazardsRoot);
            }

            if (arrowTrapPrefab != null)
            {
                Instantiate(arrowTrapPrefab, new Vector3(x + 8.5f, 8.5f, 0f), Quaternion.identity, _hazardsRoot);
                if (stage >= 2)
                {
                    Instantiate(arrowTrapPrefab, new Vector3(x + 15.5f, 8.5f, 0f), Quaternion.identity, _hazardsRoot);
                }
            }

            SpawnBiomeEnemy(theme, new Vector3(x + 16.5f, 1.5f, 0f));
            return x + w;
        }

        private int BuildGravityCorridor(int x, BiomeTheme theme, int stage)
        {
            const int w = 54;

            // Continuous overhead ceiling backing so inverted gravity never falls into sky
            PaintSolidRect(x, x + w - 1, 10, 11, theme);
            PaintPlatform(x, x + 4, -3, 0, theme);
            PaintPlatform(x + 46, x + w - 1, -3, 0, theme);

            // Ceiling step drops for inverted platforming
            PaintSolidRect(x + 9, x + 12, 9, 9, theme);
            PaintSolidRect(x + 19, x + 24, 8, 9, theme);
            PaintSolidRect(x + 35, x + 38, 8, 9, theme);

            // Lower optional floating island beneath ceiling
            PaintPlatform(x + 21, x + 25, 2, 2, theme);

            if (gravityUpPrefab != null)
            {
                Instantiate(gravityUpPrefab, new Vector3(x + 2.5f, 3.0f, 0f), Quaternion.identity, _hazardsRoot);
            }
            if (gravityDownPrefab != null)
            {
                var downZone = Instantiate(gravityDownPrefab, new Vector3(x + 48.5f, 7.0f, 0f), Quaternion.identity, _hazardsRoot);
                Vector3 s = downZone.transform.localScale;
                downZone.transform.localScale = new Vector3(s.x, Mathf.Max(s.y, 1.5f), s.z);
            }
            if (spikePrefab != null)
            {
                float[] spikeXs = { 15.5f, 27.5f, 31.5f, 41.5f };
                for (int i = 0; i < spikeXs.Length; i++)
                {
                    var ceilSpike = Instantiate(spikePrefab, new Vector3(x + spikeXs[i], 9.5f, 0f), Quaternion.identity, _hazardsRoot);
                    ceilSpike.transform.localScale = new Vector3(1f, -1f, 1f);
                }
            }
            if (invinciblePickupPrefab != null)
            {
                Instantiate(invinciblePickupPrefab, new Vector3(x + 36.5f, 6.8f, 0f), Quaternion.identity, _pickupsRoot);
            }
            if (healthPickupPrefab != null)
            {
                Instantiate(healthPickupPrefab, new Vector3(x + 23.0f, 4.2f, 0f), Quaternion.identity, _pickupsRoot);
            }

            SpawnAerialOrBiomeEnemy(theme, new Vector3(x + 29.5f, 6.2f, 0f));
            if (stage >= 3)
            {
                SpawnAerialOrBiomeEnemy(theme, new Vector3(x + 43.0f, 6.2f, 0f));
            }

            return x + w;
        }

        private int BuildMimicAmbush(int x, BiomeTheme theme, int stage)
        {
            const int w = 20;
            PaintPlatform(x, x + w - 1, -3, 0, theme);
            PaintPlatform(x + 7, x + 13, 3, 3, theme);

            PlacePropsOnSpan(theme, x + 1, x + 5, 1);
            PlacePropsOnSpan(theme, x + 15, x + 18, 1);

            if (mimicPrefab != null)
            {
                Instantiate(mimicPrefab, new Vector3(x + 10.5f, 4.5f, 0f), Quaternion.identity, _enemiesRoot);
            }
            if (healthPickupPrefab != null)
            {
                Instantiate(healthPickupPrefab, new Vector3(x + 8.2f, 4.8f, 0f), Quaternion.identity, _pickupsRoot);
            }

            SpawnBiomeEnemy(theme, new Vector3(x + 15.5f, 1.5f, 0f));
            if (stage >= 4)
            {
                SpawnBiomeEnemy(theme, new Vector3(x + 5f, 1.5f, 0f));
            }

            return x + w;
        }

        private int BuildDualPathGauntlet(int x, BiomeTheme theme, int stage)
        {
            const int w = 22;
            PaintPlatform(x, x + w - 1, -3, 0, theme);
            PaintPlatform(x + 5, x + 16, 3, 3, theme);

            if (spikePrefab != null)
            {
                Instantiate(spikePrefab, new Vector3(x + 8.5f, 1.5f, 0f), Quaternion.identity, _hazardsRoot);
                Instantiate(spikePrefab, new Vector3(x + 13.5f, 1.5f, 0f), Quaternion.identity, _hazardsRoot);
            }

            SpawnBiomeEnemy(theme, new Vector3(x + 11f, 4.5f, 0f));
            SpawnBiomeEnemy(theme, new Vector3(x + 18.5f, 1.5f, 0f));
            if (stage >= 3)
            {
                SpawnBiomeEnemy(theme, new Vector3(x + 15f, 6.2f, 0f));
            }

            return x + w;
        }

        private void PaintPlatform(int xMin, int xMax, int yMin, int yMax, BiomeTheme theme)
        {
            if (groundMap == null) return;
            for (int y = yMin; y <= yMax; y++)
            {
                TileBase tile = (y == yMax && theme.groundTopTile != null) ? theme.groundTopTile : theme.groundFillTile;
                if (tile == null) tile = theme.groundTopTile;
                for (int x = xMin; x <= xMax; x++)
                {
                    groundMap.SetTile(new Vector3Int(x, y, 0), tile);
                }
            }
        }

        private void PaintSolidRect(int xMin, int xMax, int yMin, int yMax, BiomeTheme theme)
        {
            if (groundMap == null) return;
            TileBase tile = theme.groundFillTile != null ? theme.groundFillTile : theme.groundTopTile;
            for (int y = yMin; y <= yMax; y++)
                for (int x = xMin; x <= xMax; x++)
                    groundMap.SetTile(new Vector3Int(x, y, 0), tile);
        }

        private void PlacePropsOnSpan(BiomeTheme theme, int xMin, int xMax, int surfaceY)
        {
            if (theme.decorativeProps == null || theme.decorativeProps.Length == 0)
            {
                return;
            }

            for (int x = xMin; x <= xMax; x += 3)
            {
                if (Random.value > 0.65f) continue;
                Sprite sp = theme.decorativeProps[Random.Range(0, theme.decorativeProps.Length)];
                if (sp == null) continue;

                var go = new GameObject($"Prop_{x}");
                go.transform.SetParent(_propsRoot, false);
                float halfH = sp.bounds.extents.y;
                go.transform.position = new Vector3(x + 0.5f, surfaceY + halfH, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = -2;
            }
        }

        private void SpawnBiomeEnemy(BiomeTheme theme, Vector3 pos)
        {
            if (theme.enemyPrefabs == null || theme.enemyPrefabs.Length == 0)
            {
                return;
            }

            GameObject prefab = theme.enemyPrefabs[Random.Range(0, theme.enemyPrefabs.Length)];
            if (prefab == null) return;

            // FlyingEye hovers slightly higher above the ground
            if (prefab.GetComponent<FlyingEyeAI>() != null)
            {
                pos.y += 2.2f;
            }
            Instantiate(prefab, pos, Quaternion.identity, _enemiesRoot);
        }

        private void SpawnAerialOrBiomeEnemy(BiomeTheme theme, Vector3 pos)
        {
            GameObject chosen = null;
            if (theme.enemyPrefabs != null)
            {
                for (int i = 0; i < theme.enemyPrefabs.Length; i++)
                {
                    if (theme.enemyPrefabs[i] != null && theme.enemyPrefabs[i].GetComponent<FlyingEyeAI>() != null)
                    {
                        chosen = theme.enemyPrefabs[i];
                        break;
                    }
                }
                if (chosen == null && theme.enemyPrefabs.Length > 0)
                {
                    chosen = theme.enemyPrefabs[0];
                }
            }

            if (chosen == null)
            {
                chosen = mimicPrefab;
            }
            if (chosen != null)
            {
                Instantiate(chosen, pos, Quaternion.identity, _enemiesRoot);
            }
        }

        private void FlushTilemapColliders()
        {
            if (groundMap == null || tilemapCollider == null || compositeCollider == null)
            {
                return;
            }

            compositeCollider.geometryType = CompositeCollider2D.GeometryType.Polygons;
            compositeCollider.generationType = CompositeCollider2D.GenerationType.Synchronous;
            groundMap.RefreshAllTiles();
            tilemapCollider.ProcessTilemapChanges();
            if (compositeCollider.shapeCount == 0)
            {
                tilemapCollider.enabled = false;
                tilemapCollider.enabled = true;
                tilemapCollider.ProcessTilemapChanges();
            }
            compositeCollider.GenerateGeometry();
            Physics2D.SyncTransforms();
        }

        private void ApplyAtmosphere(BiomeTheme theme)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = theme.skyColor;
            }

            foreach (var light2D in FindObjectsByType<Light2D>())
            {
                if (light2D.lightType == Light2D.LightType.Global)
                {
                    light2D.color = theme.ambientLightColor;
                    light2D.intensity = theme.ambientLightIntensity;
                }
            }
        }

        private void ClearPreviousObjects()
        {
            if (groundMap != null) groundMap.ClearAllTiles();
            if (backgroundMap != null) backgroundMap.ClearAllTiles();

            string[] containers = { "Enemies", "Hazards", "Pickups", "LevelEnd", "AmbientTorches", "Props", "FireWall", "KillZone" };
            foreach (string name in containers)
            {
                var existing = GameObject.Find(name);
                while (existing != null)
                {
                    DestroyImmediate(existing);
                    existing = GameObject.Find(name);
                }
            }
        }

        private void CreateContainers()
        {
            _enemiesRoot = new GameObject("Enemies").transform;
            _hazardsRoot = new GameObject("Hazards").transform;
            _pickupsRoot = new GameObject("Pickups").transform;
            _levelEndRoot = new GameObject("LevelEnd").transform;
            _propsRoot = new GameObject("Props").transform;
        }

        private void RestoreRunStateToPlayerAndUI(GameObject player, RunProgressManager run, BiomeTheme theme)
        {
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.ResetScore();
                ScoreManager.Instance.AddScore(run.SavedScore);
            }

            if (player != null)
            {
                if (player.TryGetComponent(out PlayerHealth health))
                {
                    health.SetCurrentHealth(run.SavedHealth);
                }
                if (player.TryGetComponent(out PlayerWeaponController weaponCtrl) && run.SavedWeapons.Count > 0)
                {
                    weaponCtrl.SetUnlockedWeapons(run.SavedWeapons);
                }
            }

            var hud = FindAnyObjectByType<HUDController>();
            if (hud != null)
            {
                hud.SetStageBanner(run.CurrentStage, RunProgressManager.TotalNormalStages, theme.displayName);
            }
        }

        private BiomeTheme ResolveTheme(BiomeId biomeId)
        {
            if (biomeId == BiomeId.Dungeon && dungeonBiome != null)
            {
                return dungeonBiome;
            }

            if (outdoorBiomes != null)
            {
                for (int i = 0; i < outdoorBiomes.Length; i++)
                {
                    if (outdoorBiomes[i] != null && outdoorBiomes[i].biomeId == biomeId)
                    {
                        return outdoorBiomes[i];
                    }
                }
                if (outdoorBiomes.Length > 0) return outdoorBiomes[0];
            }

            return dungeonBiome;
        }

        private static int PickNextChunkType(int lastType, bool allowGravity)
        {
            int maxType = allowGravity ? 6 : 6;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                int candidate = Random.Range(0, maxType);
                if (candidate != lastType)
                {
                    return candidate;
                }
            }
            return (lastType + 1) % maxType;
        }

        private static bool HasWeaponId(IReadOnlyList<WeaponData> weapons, string id)
        {
            if (weapons == null) return false;
            for (int i = 0; i < weapons.Count; i++)
            {
                if (weapons[i] != null && weapons[i].weaponId == id)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
