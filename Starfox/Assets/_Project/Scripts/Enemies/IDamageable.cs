namespace Starfox.Enemies
{
    /// <summary>
    /// Interfície unificada per a qualsevol entitat destructible (enemics, obstacles o caps).
    /// </summary>
    public interface IDamageable
    {
        float CurrentHealth { get; }
        float MaxHealth { get; }
        bool IsDead { get; }
        void TakeDamage(float amount);
    }
}
