using Godot;
using AshesOfTheCrown.Combat;
using AshesOfTheCrown.Core;
using AshesOfTheCrown.Entities.Player;
using AshesOfTheCrown.World;

namespace AshesOfTheCrown.Entities.Enemies;

public partial class BossController : CharacterBody3D
{
    [Export] public string BossName { get; set; } = "Guardião da Coroa";
    [Export] public float MaxHp { get; set; } = 500f;
    [Export] public int BiomassaReward { get; set; } = 500;
    [Export] public Hurtbox BossHurtbox { get; set; } = null!;
    [Export] public Hitbox BossHitbox { get; set; } = null!;

    [Export] public float AggroRange { get; set; } = 12f;
    [Export] public float AttackRange { get; set; } = 3.5f;
    [Export] public float AttackInterval { get; set; } = 2.0f;
    [Export] public float AttackDamage { get; set; } = 40f;
    [Export] public float MoveSpeed { get; set; } = 4.0f;
    [Export] public float Gravity { get; set; } = 24f;

    public bool IsPhaseTwo { get; private set; }
    public bool IsAlive => !_dead;

    private float _currentHp;
    private float _attackCooldown;
    private bool _dead;
    private bool _isTelegraphing;
    private float _telegraphTimer;
    private PlayerController? _player;

    public override void _Ready()
    {
        AddToGroup("enemies");
        _currentHp = MaxHp;

        if (BossHurtbox != null)
            BossHurtbox.OnHitReceived += TakeDamage;
            
        if (BossHitbox != null)
            BossHitbox.Damage = AttackDamage;
    }

    public override void _ExitTree()
    {
        if (BossHurtbox != null)
            BossHurtbox.OnHitReceived -= TakeDamage;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_dead) return;

        float dt = (float)delta;
        Vector3 velocity = Velocity;
        velocity.Y = IsOnFloor() ? 0f : velocity.Y - Gravity * dt;

        PlayerController? player = GetPlayer();
        if (player != null)
        {
            Vector3 offset = player.GlobalPosition - GlobalPosition;
            float distance = offset.Length();
            Vector3 flatDir = offset;
            flatDir.Y = 0f;

            if (flatDir.LengthSquared() > 0.0001f)
            {
                float targetYaw = Mathf.Atan2(-flatDir.X, -flatDir.Z);
                Rotation = new Vector3(0f, Mathf.LerpAngle(Rotation.Y, targetYaw, 10f * dt), 0f);
            }

            if (_isTelegraphing)
            {
                _telegraphTimer -= dt;
                velocity.X = 0f;
                velocity.Z = 0f;
                if (_telegraphTimer <= 0f)
                {
                    _isTelegraphing = false;
                    ExecuteAttack();
                }
            }
            else if (distance <= AttackRange)
            {
                velocity.X = 0f;
                velocity.Z = 0f;
                _attackCooldown -= dt;
                if (_attackCooldown <= 0f)
                {
                    StartTelegraph();
                }
            }
            else if (distance <= AggroRange)
            {
                float currentSpeed = IsPhaseTwo ? MoveSpeed * 1.5f : MoveSpeed;
                Vector3 moveDir = flatDir.Normalized();
                velocity.X = moveDir.X * currentSpeed;
                velocity.Z = moveDir.Z * currentSpeed;
            }
            else
            {
                velocity.X = 0f;
                velocity.Z = 0f;
            }
        }

        Velocity = velocity;
        MoveAndSlide();
    }

    private void StartTelegraph()
    {
        _isTelegraphing = true;
        _telegraphTimer = IsPhaseTwo ? 0.4f : 0.8f;
        GD.Print($"[{BossName}] Preparando ataque frontal telegrafado!");
    }

    private void ExecuteAttack()
    {
        _attackCooldown = IsPhaseTwo ? AttackInterval * 0.6f : AttackInterval;
        GD.Print($"[{BossName}] Executando Investida/Golpe Frontal!");
        if (BossHitbox != null)
        {
            BossHitbox.Damage = IsPhaseTwo ? AttackDamage * 1.4f : AttackDamage;
            BossHitbox.SetActive(true);
            // Desativa após breve momento
            GetTree().CreateTimer(0.3f).Timeout += () => {
                if (IsInstanceValid(BossHitbox)) BossHitbox.SetActive(false);
            };
        }
    }

    private void TakeDamage(float damage, Vector3 attackerPos)
    {
        if (_dead) return;

        _currentHp -= damage;
        GD.Print($"[{BossName}] Recebeu {damage} de dano! HP: {_currentHp}/{MaxHp}");

        // Transição de fase em 50% de HP
        if (!IsPhaseTwo && _currentHp <= MaxHp * 0.5f)
        {
            IsPhaseTwo = true;
            GD.Print($"*** [{BossName}] ENTROU NA FASE 2! Fúria ativada, velocidade e dano aumentados! ***");
        }

        if (_currentHp <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        _dead = true;
        GD.Print($"[{BossName}] Derrotado! Concedendo {BiomassaReward} de Biomassa.");

        // Spawna recompensa de Biomassa
        var biomassaScene = GD.Load<PackedScene>("res://scenes/world/biomassa_drop.tscn");
        if (biomassaScene != null)
        {
            var drop = biomassaScene.Instantiate<BiomassaDrop>();
            drop.BiomassaAmount = BiomassaReward;
            drop.GlobalPosition = GlobalPosition + Vector3.Up * 0.5f;
            GetTree().Root.AddChild(drop);
        }

        QueueFree();
    }

    private PlayerController? GetPlayer()
    {
        if (_player != null && IsInstanceValid(_player))
            return _player;

        _player = FindPlayer(GetTree().Root);
        return _player;
    }

    private static PlayerController? FindPlayer(Node node)
    {
        if (node is PlayerController player)
            return player;

        foreach (Node child in node.GetChildren())
        {
            PlayerController? found = FindPlayer(child);
            if (found != null) return found;
        }

        return null;
    }
}
