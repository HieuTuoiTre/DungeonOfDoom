using System.Collections.Generic;
using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Persists run progress across the 6 randomized outdoor stages and Stage 7 Dungeon Boss.
    /// </summary>
    public class RunProgressManager : MonoBehaviour
    {
        public const int TotalNormalStages = 6;
        public const int BossStageNumber = 7;

        public static RunProgressManager Instance { get; private set; }

        private static readonly BiomeId[] OutdoorPool =
        {
            BiomeId.Forest,
            BiomeId.Plains,
            BiomeId.Winter
        };

        private readonly List<WeaponData> _savedWeapons = new List<WeaponData>();

        public int CurrentStage { get; private set; } = 1;
        public BiomeId CurrentBiome { get; private set; } = BiomeId.Forest;
        public int SavedScore { get; private set; }
        public int SavedHealth { get; private set; } = 5;
        public IReadOnlyList<WeaponData> SavedWeapons => _savedWeapons;

        public static RunProgressManager EnsureInstance()
        {
            if (Instance != null)
            {
                return Instance;
            }

            var go = new GameObject("RunProgressManager");
            Instance = go.AddComponent<RunProgressManager>();
            DontDestroyOnLoad(go);
            Instance.StartNewRun();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void StartNewRun()
        {
            CurrentStage = 1;
            SavedScore = 0;
            SavedHealth = 5;
            _savedWeapons.Clear();
            CurrentBiome = PickRandomOutdoorBiome(null);
        }

        public bool AdvanceAfterStageClear(int score, int currentHp, int maxHp, IReadOnlyList<WeaponData> weapons)
        {
            SavedScore = Mathf.Max(0, score);
            SavedHealth = Mathf.Clamp(currentHp + 1, 1, Mathf.Max(1, maxHp));

            _savedWeapons.Clear();
            if (weapons != null)
            {
                for (int i = 0; i < weapons.Count; i++)
                {
                    if (weapons[i] != null && !_savedWeapons.Contains(weapons[i]))
                    {
                        _savedWeapons.Add(weapons[i]);
                    }
                }
            }

            CurrentStage++;
            if (CurrentStage <= TotalNormalStages)
            {
                CurrentBiome = PickRandomOutdoorBiome(CurrentBiome);
                return false;
            }

            CurrentStage = BossStageNumber;
            CurrentBiome = BiomeId.Dungeon;
            return true;
        }

        public void ForceStageForTest(int stage, BiomeId biome)
        {
            CurrentStage = Mathf.Clamp(stage, 1, BossStageNumber);
            CurrentBiome = biome;
        }

        private static BiomeId PickRandomOutdoorBiome(BiomeId? avoid)
        {
            if (avoid == null)
            {
                return OutdoorPool[Random.Range(0, OutdoorPool.Length)];
            }

            var candidates = new List<BiomeId>(OutdoorPool.Length);
            for (int i = 0; i < OutdoorPool.Length; i++)
            {
                if (OutdoorPool[i] != avoid.Value)
                {
                    candidates.Add(OutdoorPool[i]);
                }
            }

            return candidates.Count > 0
                ? candidates[Random.Range(0, candidates.Count)]
                : OutdoorPool[0];
        }
    }
}
