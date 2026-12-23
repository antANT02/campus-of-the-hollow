// Inimigo Souls-like: persegue o jogador a menos de 8m, ataca a cada 1.6s a menos de 2m
// e, ao morrer, desativa o nó e a colisão até o descanso no Farol, quando ressuscita com HP cheio na posição inicial.
using Godot;
using AshesOfTheCrown.Combat;
using AshesOfTheCrown.Core;
using AshesOfTheCrown.Entities.Player;

namespace AshesOfTheCrown.Entities;

public partial class EnemyController : CharacterBody3D
{
    [Export] public string EnemyName { get; set; } = "Aluno Infectado";
    [Export] public float MaxHp { get; set; } = 180f;
    [Export] public int BiomassaReward { get; set; } = 120;
    [Export] public Hurtbox EnemyHurtbox { get; set; } = null!;

    [Export] public float AggroRange { get; set; } = 8f;
    [Export] public float AttackRange { get; set; } = 2f;
    [Export] public float AttackInterval { get; set; } = 1.6f;
    [Export] public float AttackDamage { get; set; } = 90f;
    [Export] public float ChaseSpeed { get; set; } = 3.4f;
    [Export] public float Gravity { get; set; } = 24f;
    [Export] public float RotationSpeed { get; set; } = 8f;

    public bool IsAggroed { get; private set; }
    public bool IsAlive => !_dead;

    private float _currentHp;
    private float _attackCooldown;
    private bool _dead;
    private Vector3 _spawnPosition;
    private Vector3 _spawnRotation;
    private uint _collisionLayer;
    private uint _collisionMask;
    private PlayerController _player;

    [Export] public MeshInstance3D MeshNode { get; set; } = null!;
    
    private StandardMaterial3D _flashMaterial;
    private Material _originalMaterial;
    private float _flashTimer;
    private bool _isFlashing;

    public override void _Ready()
    {
        AddToGroup("enemies");
        _currentHp = MaxHp;
        _spawnPosition = GlobalPosition;
        _spawnRotation = GlobalRotation;
        _collisionLayer = CollisionLayer;
        _collisionMask = CollisionMask;

        if (MeshNode == null)
            MeshNode = GetNodeOrNull<MeshInstance3D>("MeshInstance3D");

        if (MeshNode != null)
        {
            _originalMaterial = MeshNode.MaterialOverride;
            _flashMaterial = new StandardMaterial3D();
            _flashMaterial.AlbedoColor = Colors.White;
        }

        if (EnemyHurtbox != null)
            EnemyHurtbox.OnHitReceived += TakeDamage;

        if (EventBus.Instance != null)
            EventBus.Instance.OnBonfireRested += OnBonfireRested;
    }


    public override void _ExitTree()
    {
        if (EnemyHurtbox != null)
            EnemyHurtbox.OnHitReceived -= TakeDamage;

        if (EventBus.Instance != null)
            EventBus.Instance.OnBonfireRested -= OnBonfireRested;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_dead)
            return;

        float dt = (float)delta;

        if (_isFlashing)
        {
            _flashTimer -= dt;
            if (_flashTimer <= 0f)
            {
                _isFlashing = false;
                if (MeshNode != null)
                    MeshNode.MaterialOverride = _originalMaterial;
            }
        }

        if (EventBus.Instance != null && EventBus.Instance.IsPlayerRestingAtFarol)
        {
            Velocity = Vector3.Zero;
            IsAggroed = false;
            return;
        }

        PlayerController player = GetPlayer();

        Vector3 velocity = Velocity;
        velocity.Y = IsOnFloor() ? 0f : velocity.Y - Gravity * dt;

        Vector3 horizontalVelocity = Vector3.Zero;
        IsAggroed = false;
        if (player != null)
        {
            Vector3 offset = player.GlobalPosition - GlobalPosition;
            float distance = offset.Length();
            Vector3 flat = offset;
            flat.Y = 0f;
            IsAggroed = distance < AggroRange;

            if (flat.LengthSquared() > 0.0001f && distance < AggroRange)
                Face(flat.Normalized(), delta);

            if (distance < AttackRange)
            {
                _attackCooldown -= dt;
                if (_attackCooldown <= 0f)
                {
                    _attackCooldown = AttackInterval;
                    TryAttack(player);
                }
            }
            else if (distance < AggroRange && flat.LengthSquared() > 0.0001f)
            {
                horizontalVelocity = flat.Normalized() * ChaseSpeed;
            }
        }

        velocity.X = horizontalVelocity.X;
        velocity.Z = horizontalVelocity.Z;
        Velocity = velocity;
        MoveAndSlide();
    }

    private void TryAttack(PlayerController player)
    {
        GD.Print($"[{EnemyName}] Atacou ({AttackDamage} de dano).");
        if (player.IsInvulnerable)
            return;

        player.Stats?.TakeDamage(AttackDamage);
    }

    private void Face(Vector3 dir, double delta)
    {
        float targetYaw = Mathf.Atan2(-dir.X, -dir.Z);
        Rotation = new Vector3(0f, Mathf.LerpAngle(Rotation.Y, targetYaw, RotationSpeed * (float)delta), 0f);
    }

    private PlayerController GetPlayer()
    {
        if (_player != null && IsInstanceValid(_player))
            return _player;

        _player = FindPlayer(GetTree().Root);
        return _player;
    }

    private static PlayerController FindPlayer(Node node)
    {
        if (node is PlayerController player)
            return player;

        foreach (Node child in node.GetChildren())
        {
            PlayerController found = FindPlayer(child);
            if (found != null)
                return found;
        }

        return null;
    }

    private void TakeDamage(float damage, Vector3 attackerPos)
    {
        if (_dead)
            return;

        _currentHp -= damage;
        GD.Print($"[EnemyController] {EnemyName} recebeu {damage} de dano. HP restante: {_currentHp}/{MaxHp}");
        GD.Print($"[{EnemyName}] Recebeu {damage} de dano! HP restante: {Mathf.Max(0, _currentHp)}/{MaxHp}");

        // Flash visual de dano
        if (MeshNode != null && _flashMaterial != null)
        {
            MeshNode.MaterialOverride = _flashMaterial;
            _isFlashing = true;
            _flashTimer = 0.12f;
        }

        // Interrupção momentânea de movimento ao receber dano
        Velocity = Vector3.Zero;
        _attackCooldown = Mathf.Max(_attackCooldown, 0.4f);

        if (_currentHp <= 0f)
            Die();
    }

    private void Die()
    {
        if (_dead)
            return;

        _dead = true;
        IsAggroed = false;
        GD.Print($"[{EnemyName}] Derrotado! +{BiomassaReward} Biomassa Residual.");
        EventBus.Instance?.EmitPlayerSouls(BiomassaReward);

        Velocity = Vector3.Zero;
        Visible = false;
        SetCollisionEnabled(false);
        ProcessMode = ProcessModeEnum.Disabled;
    }

    private void OnBonfireRested(string farolId)
    {
        _dead = false;
        IsAggroed = false;
        _currentHp = MaxHp;
        _attackCooldown = AttackInterval;
        _isFlashing = false;
        if (MeshNode != null)
            MeshNode.MaterialOverride = _originalMaterial;

        Velocity = Vector3.Zero;
        GlobalPosition = _spawnPosition;
        GlobalRotation = _spawnRotation;
        Visible = true;
        ProcessMode = ProcessModeEnum.Inherit;
        SetCollisionEnabled(true);
        GD.Print($"[{EnemyName}] Resetou/Ressuscitou após descanso em {farolId}.");
    }

    private void SetCollisionEnabled(bool enabled)
    {
        CollisionLayer = enabled ? _collisionLayer : 0;
        CollisionMask = enabled ? _collisionMask : 0;

        foreach (Node node in FindChildren("*", "CollisionShape3D", true, false))
        {
            if (node is CollisionShape3D shape)
                shape.Disabled = !enabled;
        }
    }
}
