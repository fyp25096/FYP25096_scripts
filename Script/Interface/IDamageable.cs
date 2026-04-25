using UnityEngine;

/// <summary>
/// Interface for objects that are damageable.
/// </summary>
public interface IDamageable
{ 
    /// <summary>
    /// Called when the object is damaged.
    /// </summary>
    /// <param name="damage">The damage value.</param>
    /// <param name="damageSourcePos">The source world position of the damage.</param>
    /// <param name="impactForce">The impact force.</param>
    void TakeDamage(int damage, Vector2 damageSourcePos, float impactForce);

    /// <summary>
    /// Called when the object's health reaches zero.
    /// </summary>
    void OnDeath();
}
