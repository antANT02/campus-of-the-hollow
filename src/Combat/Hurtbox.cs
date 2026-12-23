using Godot;
using System;

namespace AshesOfTheCrown.Combat;

public partial class Hurtbox : Area3D
{
    public event Action<float, Vector3>? OnHitReceived;

    public void ReceiveHit(float damage, Vector3 attackerPosition)
    {
        OnHitReceived?.Invoke(damage, attackerPosition);
    }
}