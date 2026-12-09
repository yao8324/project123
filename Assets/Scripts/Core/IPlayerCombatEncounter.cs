using UnityEngine;

namespace ArcaneArchive.Core
{
    public interface IPlayerCombatEncounter
    {
        BossDefinition Definition { get; }
        Camera View { get; }
        bool IsActive { get; }
        bool IsPaused { get; }
        bool IsFinished { get; }
        bool CanFight { get; }
        float BattleTime { get; }
        float BossHealth { get; }
        float MaxBossHealth { get; }
        string DisplayName { get; }
        string CombatNarrative { get; }
        string Message { get; }
        Transform EffectRoot { get; }

        bool TryMeleeHit(float reach, float arc, float damage, float poiseDamage, bool interrupt);
        void FirePlayerBolt(float damage, bool empowered);
        void Feedback(string message, float duration);
        void PlaySound(AudioClip clip, float volume);
        void StaggerBoss(bool parry);
        void OnPlayerDamaged(float damage, bool defeated, Vector3? source);
        void PlayerGuarded();
    }
}
