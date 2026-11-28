using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Central ScriptableObject registry holding looping music, biome ambience, and combat/UI SFX clips.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "DungeonOfDoom/Sound Library")]
    public class SoundLibrary : ScriptableObject
    {
        [Header("Music (Looping)")]
        public AudioClip menuMusic;
        public AudioClip forestPlainsMusic;
        public AudioClip winterMusic;
        public AudioClip bossMusic;

        [Header("Ambient (Looping)")]
        public AudioClip forestAmbient;
        public AudioClip winterAmbient;
        public AudioClip dungeonAmbient;

        [Header("Player & UI SFX")]
        public AudioClip jumpClip;
        public AudioClip dashClip;
        public AudioClip shootClip;
        public AudioClip weaponSwitchClip;
        public AudioClip gravityFlipClip;
        public AudioClip hurtClip;
        public AudioClip pickupClip;
        public AudioClip buttonClickClip;
        public AudioClip victoryClip;
        public AudioClip gameOverClip;

        [Header("Enemy & Boss SFX")]
        public AudioClip enemyHitClip;
        public AudioClip enemyDefeatedClip;
        public AudioClip bossAttackClip;
        public AudioClip bossTransformClip;
        public AudioClip abyssalSpellSlamClip;
    }
}
