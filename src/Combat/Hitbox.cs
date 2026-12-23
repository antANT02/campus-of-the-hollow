using Godot;
using System.Collections.Generic;

namespace AshesOfTheCrown.Combat;

public partial class Hitbox : Area3D
{
    [Export] public float Damage { get; set; } = 120f;
    private readonly HashSet<ulong> _alreadyHit = new();

    public override void _Ready()
    {
        Monitoring = false;
        Monitorable = false;
        AreaEntered += OnAreaEntered;
    }

    public void SetActive(bool active)
    {
        if (active && !Monitoring)
        {
            _alreadyHit.Clear();
            GD.Print("[Hitbox] Ataque ATIVADO!");
            CheckOverlappingImmediately();
        }

        Monitoring = active;
    }

    private void CheckOverlappingImmediately()
    {
        foreach (Area3D area in GetOverlappingAreas())
        {
            ProcessHit(area);
        }
    }

    private void OnAreaEntered(Area3D area)
    {
        ProcessHit(area);
    }

    private void ProcessHit(Area3D area)
    {
        if (area is not Hurtbox hurtbox) return;

        ulong targetId = hurtbox.GetInstanceId();
        if (_alreadyHit.Contains(targetId)) return;

        _alreadyHit.Add(targetId);
        hurtbox.ReceiveHit(Damage, GlobalPosition);
    }
}