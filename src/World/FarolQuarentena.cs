using Godot;
using AshesOfTheCrown.Core;
using AshesOfTheCrown.Entities;
using AshesOfTheCrown.Entities.Player;

namespace AshesOfTheCrown.World;

public partial class FarolQuarentena : Area3D
{
    [Export] public string FarolId { get; set; } = "farol_patio_central";
    [Export] public string FarolNome { get; set; } = "Pátio Central dos Pavilhões";
    [Export] public int FlagId { get; set; } = 10002;
    [Export] public float ThreatRange { get; set; } = 8f;

    private PlayerController? _playerNearby;
    private bool _lit;

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
        BodyExited += OnBodyExited;

        if (EventBus.Instance != null)
        {
            EventBus.Instance.OnBonfireRested += OnBonfireRested;
        }
    }

    public override void _ExitTree()
    {
        BodyEntered -= OnBodyEntered;
        BodyExited -= OnBodyExited;

        if (EventBus.Instance != null)
        {
            EventBus.Instance.OnBonfireRested -= OnBonfireRested;
        }

        if (_playerNearby != null && EventBus.Instance?.IsPlayerRestingAtFarol == true)
        {
            StopResting();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_playerNearby == null && EventBus.Instance?.IsPlayerRestingAtFarol == true)
        {
            var player = FindPlayer(GetTree().Root);
            if (player != null && GlobalPosition.DistanceTo(player.GlobalPosition) <= ThreatRange)
            {
                _playerNearby = player;
            }
        }
    }

    private void OnBonfireRested(string farolId)
    {
        if (farolId == FarolId)
        {
            foreach (Node3D body in GetOverlappingBodies())
            {
                if (body is PlayerController player)
                {
                    _playerNearby = player;
                    break;
                }
            }

            if (_playerNearby == null)
            {
                var player = FindPlayer(GetTree().Root);
                if (player != null && GlobalPosition.DistanceTo(player.GlobalPosition) <= ThreatRange)
                {
                    _playerNearby = player;
                }
            }
        }
    }

    private static PlayerController? FindPlayer(Node node)
    {
        if (node is PlayerController player)
            return player;

        foreach (Node child in node.GetChildren())
        {
            PlayerController? found = FindPlayer(child);
            if (found != null)
                return found;
        }

        return null;
    }

    private void OnBodyEntered(Node3D body)
    {
        if (body is PlayerController player)
        {
            _playerNearby = player;
            GD.Print($"[Farol] Pressione E para descansar em: {FarolNome}");
        }
    }

    private void OnBodyExited(Node3D body)
    {
        if (body == _playerNearby)
        {
            if (EventBus.Instance?.IsPlayerRestingAtFarol == true)
            {
                StopResting();
            }
            _playerNearby = null;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_playerNearby == null) return;

        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.E)
        {
            bool resting = EventBus.Instance?.IsPlayerRestingAtFarol ?? false;
            if (!resting)
                RestAtFarol(_playerNearby);
            else
                StopResting();
        }
    }

    private void RestAtFarol(PlayerController player)
    {
        if (HasHostileEnemyNearby())
        {
            GD.Print("[Farol] Não é possível descansar com inimigos próximos!");
            return;
        }

        if (!_lit)
        {
            _lit = true;
            EventBus.Instance?.Flags.SetFlag(FlagId, true);
            GD.Print($"[Farol] FAROL ACESO: {FarolNome}");
        }

        if (player.Stats != null)
        {
            player.Stats.Heal(player.Stats.MaxHp);
            player.Stats.RefillDoceHp();
        }

        EventBus.Instance?.EmitBonfireRested(FarolId);
        EventBus.Instance?.SetPlayerResting(true);
        GD.Print($"[Farol] Descansando em {FarolNome}. HP restaurado e Doce de HP reabastecido. Pressione E novamente para levantar.");
    }

    private void StopResting()
    {
        EventBus.Instance?.SetPlayerResting(false);
        GD.Print($"[Farol] Levantou-se do descanso em {FarolNome}.");
    }

    private bool HasHostileEnemyNearby()
    {
        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is EnemyController enemy && BlocksRest(enemy))
                return true;
        }

        return HasHostileEnemy(GetTree().Root);
    }

    private bool HasHostileEnemy(Node node)
    {
        if (node is EnemyController enemy && BlocksRest(enemy))
            return true;

        foreach (Node child in node.GetChildren())
        {
            if (HasHostileEnemy(child))
                return true;
        }

        return false;
    }

    private bool BlocksRest(EnemyController enemy)
    {
        if (!enemy.IsAlive)
            return false;

        if (enemy.IsAggroed)
            return true;

        return GlobalPosition.DistanceTo(enemy.GlobalPosition) <= ThreatRange;
    }
}
