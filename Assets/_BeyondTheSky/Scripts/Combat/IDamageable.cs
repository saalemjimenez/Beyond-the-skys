using UnityEngine;

namespace BeyondTheSky.Combat
{
    public interface IDamageable
    {
        string DisplayName { get; }
        float CurrentHP { get; }
        float MaxHP { get; }
        bool IsAlive { get; }
        Transform LockOnPoint { get; }

        void TakeDamage(float damage, float postureDamage, Vector3 hitPoint, Vector3 knockbackDir, bool isHeavyAttack);
    }
}
