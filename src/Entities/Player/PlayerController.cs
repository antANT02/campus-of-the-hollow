using Godot;
using AshesOfTheCrown.Core;
using AshesOfTheCrown.Core.Input;
using AshesOfTheCrown.Combat;
using AshesOfTheCrown.Entities.States;
using AshesOfTheCrown.World;

namespace AshesOfTheCrown.Entities.Player;

public partial class PlayerController : CharacterBody3D
{
    [Export] public float MoveSpeed { get; set; } = 5.2f;
    [Export] public float RollSpeed { get; set; } = 8.5f;
    [Export] public float RotationSpeed { get; set; } = 12f;
    [Export] public float Gravity { get; set; } = 24f;
    [Export] public float MouseSensitivity { get; set; } = 0.0025f;

    [Export] public Node3D CameraPivot { get; set; } = null!;
    [Export] public StatsComponent Stats { get; set; } = null!;
    [Export] public Hitbox WeaponHitbox { get; set; } = null!;
    [Export] public AnimationPlayer? AnimPlayer { get; set; }

    public InputBuffer Buffer { get; } = new(0.18f);
    public bool IsInvulnerable { get; set; }

    public LocomotionState LocomotionState { get; private set; } = null!;
    public RollState RollState { get; private set; } = null!;
    public AttackLightState AttackLightState { get; private set; } = null!;

    private readonly PlayerStateMachine _fsm = new();
    private Vector3 _cameraOffset = new Vector3(0f, 1.6f, 0f);
    private float _cameraYaw;
    private float _cameraPitch = -0.25f;
    private bool _dead;
    private float _respawnTimer;
    private Vector3 _respawnPosition;
    private Vector3 _respawnRotation;
    private string _respawnFarolId = "inicio";
    private const float RespawnDelay = 2.5f;
    private BiomassaDrop? _currentBiomassaDrop;
    private float _doceHpTimer;
    private Node3D? _doceHpNode;

    public override void _Ready()
    {
        Input.MouseMode = Input.MouseModeEnum.Captured;
        AnimPlayer ??= GetNodeOrNull<AnimationPlayer>("VisualRoot/Ch08_nonPBR/AnimationPlayer");
        if (AnimPlayer != null && AnimPlayer.HasAnimation("combo_espada/mixamo_com"))
        {
            var comboAnim = AnimPlayer.GetAnimation("combo_espada/mixamo_com");
            if (comboAnim != null)
            {
                for (int i = 0; i < comboAnim.GetTrackCount(); i++)
                {
                    string trackPath = comboAnim.TrackGetPath(i).ToString();
                    if (trackPath.Contains("Hips") || trackPath.Contains("mixamorig_Hips"))
                    {
                        if (comboAnim.TrackGetType(i) == Animation.TrackType.Position3D)
                        {
                            for (int k = 0; k < comboAnim.TrackGetKeyCount(i); k++)
                            {
                                Vector3 keyVal = (Vector3)comboAnim.TrackGetKeyValue(i, k);
                                comboAnim.TrackSetKeyValue(i, k, new Vector3(0f, keyVal.Y, 0f));
                            }
                        }
                    }
                }
                GD.Print("[PlayerController] Deslocamento horizontal X e Z removido com sucesso das trilhas do Hips em combo_espada/mixamo_com.");
            }
        }
        
        // Referência da Hitbox dentro de BoneAttachment3D/espada_antiga/Hitbox conforme solicitado
        WeaponHitbox ??= GetNodeOrNull<Hitbox>("VisualRoot/Ch08_nonPBR/GeneralSkeleton/BoneAttachment3D_RightHand/espada_antiga/WeaponHitbox");
        if (WeaponHitbox != null)
        {
            GD.Print("[PlayerController] WeaponHitbox encontrada com sucesso em BoneAttachment3D/espada_antiga/WeaponHitbox.");
        }
        else
        {
            GD.PrintErr("[PlayerController] ERRO: WeaponHitbox NÃO encontrada no caminho esperado!");
        }

        _doceHpNode = GetNodeOrNull<Node3D>("VisualRoot/Ch08_nonPBR/GeneralSkeleton/BoneAttachment3D_RightHand/doce_hp");
        if (_doceHpNode != null)
            _doceHpNode.Visible = false;
        GD.Print(AnimPlayer == null ? "[Anim] AnimPlayer é NULL!" : $"[Anim] Encontradas: {string.Join(", ", AnimPlayer.GetAnimationList())}");

        if (CameraPivot != null)
        {
            _cameraOffset = CameraPivot.Position;
            CameraPivot.TopLevel = true;
            CameraPivot.GlobalPosition = GlobalPosition + _cameraOffset;
            _cameraYaw = CameraPivot.GlobalRotation.Y;
            _cameraPitch = CameraPivot.GlobalRotation.X;
        }

        LocomotionState = new LocomotionState(this, _fsm);
        RollState = new RollState(this, _fsm);
        AttackLightState = new AttackLightState(this, _fsm);
        _fsm.Initialize(LocomotionState);

        _respawnPosition = GlobalPosition;
        _respawnRotation = GlobalRotation;

        if (EventBus.Instance != null)
        {
            EventBus.Instance.OnPlayerDied += OnPlayerDied;
            EventBus.Instance.OnBonfireRested += OnBonfireRested;
            EventBus.Instance.OnPlayerRestingChanged += OnPlayerRestingChanged;
        }
    }

    public override void _ExitTree()
    {
        if (EventBus.Instance == null)
            return;

        EventBus.Instance.OnPlayerDied -= OnPlayerDied;
        EventBus.Instance.OnBonfireRested -= OnBonfireRested;
        EventBus.Instance.OnPlayerRestingChanged -= OnPlayerRestingChanged;
    }

    private void OnPlayerRestingChanged(bool resting)
    {
        IsInvulnerable = resting;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_dead)
            return;

        if (@event is InputEventMouseMotion motion && CameraPivot != null)
        {
            _cameraYaw -= motion.Relative.X * MouseSensitivity;
            _cameraPitch = Mathf.Clamp(_cameraPitch - motion.Relative.Y * MouseSensitivity, -0.8f, 0.5f);
            return;
        }

        if (EventBus.Instance != null && EventBus.Instance.IsPlayerRestingAtFarol)
            return;

        if (@event.IsActionPressed("sprint_roll"))
            Buffer.RegisterAction("sprint_roll");
        else if (@event.IsActionPressed("attack_light"))
            Buffer.RegisterAction("attack_light");
        else if (@event.IsActionPressed("heal"))
            TryUseDoceHpAction();

        // Tecla T apenas para testar tomar dano e curar com o Doce de HP
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.T)
            Stats?.TakeDamage(100f);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_doceHpTimer > 0f)
        {
            _doceHpTimer -= (float)delta;
            if (_doceHpTimer <= 0f && _doceHpNode != null)
            {
                _doceHpNode.Visible = false;
            }
        }

        if (_dead)
        {
            Velocity = Vector3.Zero;
            _respawnTimer -= (float)delta;
            if (_respawnTimer <= 0f)
                Respawn();
        }
        else if (EventBus.Instance != null && EventBus.Instance.IsPlayerRestingAtFarol)
        {
            Velocity = Vector3.Zero;
            if (_fsm.CurrentState != LocomotionState)
                _fsm.ChangeState(LocomotionState);
        }
        else
        {
            Buffer.Tick(delta);
            _fsm.PhysicsUpdate(delta);
        }

        if (CameraPivot != null)
        {
            CameraPivot.GlobalPosition = GlobalPosition + _cameraOffset;
            CameraPivot.GlobalRotation = new Vector3(_cameraPitch, _cameraYaw, 0f);
        }

        if (_dead)
        {
            PlayAnim("Death/mixamo_com");
        }
        else if (EventBus.Instance?.IsPlayerRestingAtFarol == true)
        {
            PlayAnim("idle_espada/mixamo_com");
        }
        else if (_fsm.CurrentState == RollState)
        {
            PlayAnim("roll/mixamo_com");
        }
        else if (_doceHpTimer > 0f)
        {
            PlayAnim("comer_doce/mixamo_com");
        }
        else if (_fsm.CurrentState == AttackLightState)
        {
            PlayAnim("combo_espada/mixamo_com");
        }
        else if (new Vector3(Velocity.X, 0f, Velocity.Z).Length() > 0.1f)
        {
            PlayAnim("Run/mixamo_com");
        }
        else
        {
            PlayAnim("idle_espada/mixamo_com");
        }
    }

    private void TryUseDoceHpAction()
    {
        if (_dead || Stats == null || Stats.CurrentDoceHp <= 0 || Stats.CurrentHp >= Stats.MaxHp || _doceHpTimer > 0f)
            return;

        if (Stats.TryUseDoceHp())
        {
            _doceHpTimer = 1.6f;
            if (_doceHpNode != null)
                _doceHpNode.Visible = true;
        }
    }

    private void OnPlayerDied()
    {
        if (_dead)
            return;

        _dead = true;
        _respawnTimer = RespawnDelay;
        Buffer.Clear();
        _doceHpTimer = 0f;
        if (_doceHpNode != null)
            _doceHpNode.Visible = false;

        if (_fsm.CurrentState != LocomotionState)
            _fsm.ChangeState(LocomotionState);

        Velocity = Vector3.Zero;
        SetWeaponHitboxActive(false);
        IsInvulnerable = false;

        int droppedAmount = Stats.ConsumeAllBiomassa();
        if (droppedAmount > 0)
        {
            if (IsInstanceValid(_currentBiomassaDrop))
            {
                _currentBiomassaDrop.QueueFree();
            }
            var drop = new BiomassaDrop { BiomassaAmount = droppedAmount };
            GetTree().CurrentScene.AddChild(drop);
            drop.GlobalPosition = GlobalPosition + Vector3.Up * 0.6f;
            _currentBiomassaDrop = drop;
        }
    }

    private void OnBonfireRested(string farolId)
    {
        if (_dead)
            return;

        _respawnFarolId = farolId;
        _respawnPosition = GlobalPosition;
        _respawnRotation = GlobalRotation;
    }

    private void Respawn()
    {
        GlobalPosition = _respawnPosition;
        GlobalRotation = _respawnRotation;
        Stats?.ResetForRespawn();

        _fsm.ForceState(LocomotionState);
        Buffer.Clear();
        Velocity = Vector3.Zero;
        SetWeaponHitboxActive(false);
        _dead = false;
        _doceHpTimer = 0f;
        if (_doceHpNode != null)
            _doceHpNode.Visible = false;

        EventBus.Instance?.EmitBonfireRested(_respawnFarolId);
        EventBus.Instance?.SetPlayerResting(true);
    }

    public Vector3 GetCameraRelativeInput()
    {
        Vector2 input = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
        if (input.LengthSquared() < 0.001f || CameraPivot == null) return Vector3.Zero;

        Vector3 forward = -CameraPivot.GlobalTransform.Basis.Z;
        Vector3 right = CameraPivot.GlobalTransform.Basis.X;
        forward.Y = 0f;
        right.Y = 0f;
        return (forward.Normalized() * -input.Y + right.Normalized() * input.X).Normalized();
    }

    public void ApplyMovement(double delta, float speed)
    {
        if (_doceHpTimer > 0f)
            speed *= 0.4f;

        Vector3 dir = GetCameraRelativeInput();
        float vy = IsOnFloor() ? 0f : Velocity.Y - Gravity * (float)delta;

        if (dir.LengthSquared() < 0.001f)
            Velocity = new Vector3(0f, vy, 0f);
        else
            Velocity = new Vector3(dir.X * speed, vy, dir.Z * speed);

        if (dir.LengthSquared() > 0.01f)
            RotateToward(dir, delta);

        MoveAndSlide();
    }

    public void RotateToward(Vector3 dir, double delta)
    {
        float targetYaw = Mathf.Atan2(-dir.X, -dir.Z);
        Rotation = new Vector3(0f, Mathf.LerpAngle(Rotation.Y, targetYaw, RotationSpeed * (float)delta), 0f);
    }

    public void PlayAnim(string name)
    {
        if (AnimPlayer == null)
        {
            GD.Print("[Anim] AnimPlayer está null!");
            return;
        }
        if (!AnimPlayer.HasAnimation(name))
        {
            GD.Print($"[Anim] Animação não encontrada: {name}");
            return;
        }
        if (AnimPlayer.CurrentAnimation != name)
            AnimPlayer.Play(name);
    }

    public void SetWeaponHitboxActive(bool active)
    {
        WeaponHitbox?.SetActive(active);
    }
}