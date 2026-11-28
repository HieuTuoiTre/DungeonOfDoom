using UnityEngine;
using UnityEngine.Tilemaps;

namespace DungeonOfDoom
{
    public enum BiomeId
    {
        Forest,
        Plains,
        Winter,
        Dungeon
    }

    /// <summary>
    /// Defines visual tiles, sky/lighting atmosphere, decorative props, and enemy roster for a biome.
    /// </summary>
    [CreateAssetMenu(fileName = "BiomeTheme", menuName = "DungeonOfDoom/Biome Theme")]
    public class BiomeTheme : ScriptableObject
    {
        [Header("Identity & Atmosphere")]
        public BiomeId biomeId = BiomeId.Forest;
        public string displayName = "American Forest";
        public Color skyColor = new Color32(27, 53, 56, 255);
        public Color ambientLightColor = Color.white;
        public float ambientLightIntensity = 0.95f;

        [Header("Tiles")]
        public TileBase groundTopTile;
        public TileBase groundFillTile;
        public TileBase backgroundTile;
        public bool fillBackgroundTiles = false;

        [Header("Props & Enemies")]
        public Sprite[] decorativeProps;
        public GameObject[] enemyPrefabs;
    }
}
