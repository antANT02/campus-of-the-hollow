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
    // Mid-Roll @ 60 FPS: Total 0.60s (36f) | i-frames: 0.00s a 0.22s (13f)
    private const float Duration = 0.60f;
    private const float IFrameEnd = 0.22f;
    private Vector3 _rollDir;

    public RollState(PlayerController p, PlayerStateMachine m) : base(p, m) { }

    public override void Enter()
    {
        base.Enter();
        Vector3 inputDir = Player.GetCameraRelativeInput();
        _rollDir = inputDir.LengthSquared() > 0.01f ? inputDir : -Player.GlobalTransform.Basis.Z;
        Player.IsInvulnerable = true;
    }

    public override void Exit()
    {
        Player.IsInvulnerable = false;
    }

    public override void PhysicsUpdate(double delta)
    {
        base.PhysicsUpdate(delta);
        Player.IsInvulnerable = StateTime <= IFrameEnd;

        float speed = StateTime < 0.40f ? Player.RollSpeed : Player.RollSpeed * 0.25f;
        Player.Velocity = new Vector3(_rollDir.X * speed, Player.Velocity.Y - Player.Gravity * (float)delta, _rollDir.Z * speed);
        Player.RotateToward(_rollDir, delta);
        Player.MoveAndSlide();

        if (StateTime >= Duration)
            Machine.ChangeState(Player.LocomotionState);
    }
}

public sealed class AttackLightState : PlayerState
{
    // Espada Reta R1 @ 60 FPS: Startup 10f (0.16s) | Active 6f (0.10s) | Recovery 18f (0.30s)
    private const float StartupEnd = 0.16f;
    private const float ActiveEnd = 0.26f;
    private const float TotalDuration = 0.56f;

    public AttackLightState(PlayerController p, PlayerStateMachine m) : base(p, m) { }

    public override void Enter()
    {
        base.Enter();
        Player.SetWeaponHitboxActive(false);
    }

    public override void Exit()
    {
        Player.SetWeaponHitboxActive(false);
    }

    public override void PhysicsUpdate(double delta)
    {
        base.PhysicsUpdate(delta);

        bool active = StateTime >= StartupEnd && StateTime <= ActiveEnd;
        Player.SetWeaponHitboxActive(active);

        // Desaceleração durante o golpe (Animation Commitment)
        Player.Velocity = new Vector3(0f, Player.Velocity.Y - Player.Gravity * (float)delta, 0f);
        Player.MoveAndSlide();

        if (StateTime >= TotalDuration)
        {
            if (Player.Buffer.Consume("sprint_roll") && Player.Stats.TryConsumeStamina(22f))
                Machine.ChangeState(Player.RollState);
            else
                Machine.ChangeState(Player.LocomotionState);
        }
    }
}