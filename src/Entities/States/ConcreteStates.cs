using Godot;
using AshesOfTheCrown.Entities.Player;

namespace AshesOfTheCrown.Entities.States;

public sealed class LocomotionState : PlayerState
{
    public LocomotionState(PlayerController p, PlayerStateMachine m) : base(p, m) { }

    public override void PhysicsUpdate(double delta)
    {
        base.PhysicsUpdate(delta);

        if (Player.Buffer.Consume("sprint_roll") && Player.Stats.TryConsumeStamina(22f))
        {
            Machine.ChangeState(Player.RollState);
            return;
        }

        if (Player.Buffer.Consume("attack_light") && Player.Stats.TryConsumeStamina(20f))
        {
            Machine.ChangeState(Player.AttackLightState);
            return;
        }

        Player.ApplyMovement(delta, Player.MoveSpeed);
    }
}

public sealed class RollState : PlayerState
{
    private float _duration = 0.85f;
    private const float IFrameEnd = 0.25f;
    private Vector3 _rollDir;

    // Propriedade/variável para futuro sistema de peso de armadura (ex: modificador de velocidade do roll)
    public float ArmorWeightMultiplier { get; set; } = 1.0f;

    public RollState(PlayerController p, PlayerStateMachine m) : base(p, m) { }

    public override void Enter()
    {
        base.Enter();
        Vector3 inputDir = Player.GetCameraRelativeInput();
        _rollDir = inputDir.LengthSquared() > 0.01f ? inputDir : -Player.GlobalTransform.Basis.Z;
        Player.IsInvulnerable = true;

        if (Player.AnimPlayer != null && Player.AnimPlayer.HasAnimation("roll/mixamo_com"))
        {
            var anim = Player.AnimPlayer.GetAnimation("roll/mixamo_com");
            if (anim != null)
            {
                float animLen = (float)anim.Length;
                float speedScale = 1.6f * ArmorWeightMultiplier;
                Player.AnimPlayer.SpeedScale = speedScale;
                Player.AnimPlayer.Play("roll/mixamo_com");
                _duration = animLen / speedScale;
            }
        }
    }

    public override void Exit()
    {
        Player.IsInvulnerable = false;
        if (Player.AnimPlayer != null)
        {
            Player.AnimPlayer.SpeedScale = 1.0f;
        }
    }

    public override void PhysicsUpdate(double delta)
    {
        base.PhysicsUpdate(delta);
        Player.IsInvulnerable = StateTime <= IFrameEnd;

        float speed = StateTime < (_duration * 0.7f) ? Player.RollSpeed : Player.RollSpeed * 0.15f;
        Player.Velocity = new Vector3(_rollDir.X * speed, Player.Velocity.Y - Player.Gravity * (float)delta, _rollDir.Z * speed);
        Player.RotateToward(_rollDir, delta);
        Player.MoveAndSlide();

        if (StateTime >= _duration)
            Machine.ChangeState(Player.LocomotionState);
    }
}

public sealed class AttackLightState : PlayerState
{
    private const float SpeedScaleVal = 1.8f;
    private float _startupEnd = 0.12f;
    private float _activeEnd = 0.38f;
    private float _totalDuration = 0.56f;
    private Vector3 _attackDir;

    public AttackLightState(PlayerController p, PlayerStateMachine m) : base(p, m) { }

    public override void Enter()
    {
        base.Enter();
        Player.SetWeaponHitboxActive(false);

        Vector3 inputDir = Player.GetCameraRelativeInput();
        if (inputDir.LengthSquared() > 0.01f)
        {
            _attackDir = inputDir;
        }
        else
        {
            _attackDir = -Player.GlobalTransform.Basis.Z;
        }

        float targetYaw = Mathf.Atan2(-_attackDir.X, -_attackDir.Z);
        Player.Rotation = new Vector3(0f, targetYaw, 0f);

        var visualRoot = Player.GetNodeOrNull<Node3D>("VisualRoot");
        if (visualRoot != null)
        {
            visualRoot.Rotation = Vector3.Zero;
        }

        if (Player.AnimPlayer != null && Player.AnimPlayer.HasAnimation("combo_espada/mixamo_com"))
        {
            var anim = Player.AnimPlayer.GetAnimation("combo_espada/mixamo_com");
            if (anim != null)
            {
                float animLen = (float)anim.Length;
                _totalDuration = animLen / SpeedScaleVal;
                _startupEnd = 0.16f / SpeedScaleVal;
                _activeEnd = 0.38f / SpeedScaleVal;

                Player.AnimPlayer.SpeedScale = SpeedScaleVal;
                Player.AnimPlayer.Play("combo_espada/mixamo_com");
            }
        }
    }

    public override void Exit()
    {
        Player.SetWeaponHitboxActive(false);
        Player.Velocity = new Vector3(0f, Player.Velocity.Y, 0f);
        if (Player.AnimPlayer != null)
        {
            Player.AnimPlayer.SpeedScale = 1.0f;
        }
    }

    public override void PhysicsUpdate(double delta)
    {
        base.PhysicsUpdate(delta);

        float targetYaw = Mathf.Atan2(-_attackDir.X, -_attackDir.Z);
        Player.Rotation = new Vector3(0f, targetYaw, 0f);

        bool active = StateTime >= _startupEnd && StateTime <= _activeEnd;
        Player.SetWeaponHitboxActive(active);

        float normalizedTime = Mathf.Clamp(StateTime / _totalDuration, 0f, 1f);
        float forwardSpeed = 0f;
        if (normalizedTime < 0.2f)
        {
            forwardSpeed = 2.0f * (normalizedTime / 0.2f);
        }
        else if (normalizedTime < 0.8f)
        {
            forwardSpeed = 2.0f;
        }
        else if (normalizedTime < 1.0f)
        {
            float t = (normalizedTime - 0.8f) / 0.2f;
            forwardSpeed = Mathf.Lerp(2.0f, 0.0f, t);
        }

        Player.Velocity = new Vector3(_attackDir.X * forwardSpeed, Player.Velocity.Y - Player.Gravity * (float)delta, _attackDir.Z * forwardSpeed);
        Player.MoveAndSlide();

        if (StateTime >= _totalDuration)
        {
            Player.Velocity = new Vector3(0f, Player.Velocity.Y, 0f);
            if (Player.Buffer.Consume("sprint_roll") && Player.Stats.TryConsumeStamina(22f))
                Machine.ChangeState(Player.RollState);
            else
                Machine.ChangeState(Player.LocomotionState);
        }
    }
}