using System;

namespace DungeonOfDoom
{
    /// <summary>
    /// Central event bus for future audio playback without coupling gameplay scripts to AudioSources.
    /// </summary>
    public static class AudioHook
    {
        public static event Action OnJump;
        public static event Action OnDash;
        public static event Action OnShoot;
        public static event Action OnWeaponSwitch;
        public static event Action OnGravityFlip;
        public static event Action OnHurt;
        public static event Action OnPickup;
        public static event Action OnVictory;
        public static event Action OnGameOver;
        public static event Action OnButtonClick;
        public static event Action OnEnemyHit;
        public static event Action OnEnemyDefeated;
        public static event Action OnBossAttack;
        public static event Action OnBossTransform;
        public static event Action OnAbyssalSpellSlam;

        public static void RaiseJump() => OnJump?.Invoke();
        public static void RaiseDash() => OnDash?.Invoke();
        public static void RaiseShoot() => OnShoot?.Invoke();
        public static void RaiseWeaponSwitch() => OnWeaponSwitch?.Invoke();
        public static void RaiseGravityFlip() => OnGravityFlip?.Invoke();
        public static void RaiseHurt() => OnHurt?.Invoke();
        public static void RaisePickup() => OnPickup?.Invoke();
        public static void RaiseVictory() => OnVictory?.Invoke();
        public static void RaiseGameOver() => OnGameOver?.Invoke();
        public static void RaiseButtonClick() => OnButtonClick?.Invoke();
        public static void RaiseEnemyHit() => OnEnemyHit?.Invoke();
        public static void RaiseEnemyDefeated() => OnEnemyDefeated?.Invoke();
        public static void RaiseBossAttack() => OnBossAttack?.Invoke();
        public static void RaiseBossTransform() => OnBossTransform?.Invoke();
        public static void RaiseAbyssalSpellSlam() => OnAbyssalSpellSlam?.Invoke();
    }
}
