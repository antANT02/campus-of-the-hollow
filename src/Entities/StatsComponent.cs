using Godot;
using AshesOfTheCrown.Core;

namespace AshesOfTheCrown.Entities;

public partial class StatsComponent : Node
{
    [Export] public float MaxHp { get; set; } = 450f;
    [Export] public float MaxFp { get; set; } = 100f;
    [Export] public float MaxStamina { get; set; } = 100f;

    [Export] public float StaminaRegenPerSec { get; set; } = 45f;
    [Export] public float RegenDelayNormal { get; set; } = 0.65f;
    [Export] public float RegenDelayExhausted { get; set; } = 1.15f;

    [Export] public int MaxDoceHp { get; set; } = 3;
    [Export] public float DoceHpHealAmount { get; set; } = 220f;

    public float CurrentHp { get; private set; }
    public float CurrentFp { get; private set; }
    public float CurrentStamina { get; private set; }
    public int CurrentDoceHp { get; private set; }
    public int CurrentBiomassa { get; private set; }
    public bool IsEmbered { get; private set; }

    private float _staminaRegenTimer;
    private bool _isExhausted;
    private bool _isDead;

    public override void _Ready()
    {
        CurrentHp = MaxHp;
        CurrentFp = MaxFp;
        CurrentStamina = MaxStamina;
        CurrentDoceHp = MaxDoceHp;
        CurrentBiomassa = 0;

        if (EventBus.Instance != null)
            EventBus.Instance.OnPlayerSoulsChanged += AddBiomassa;

        CallDeferred(nameof(BroadcastAll));
    }

    public override void _ExitTree()
    {
        if (EventBus.Instance != null)
            EventBus.Instance.OnPlayerSoulsChanged -= AddBiomassa;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_staminaRegenTimer > 0f)
        {
            _staminaRegenTimer -= (float)delta;
            return;
        }

        if (CurrentStamina < MaxStamina)
        {
            CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + StaminaRegenPerSec * (float)delta);
            if (_isExhausted && CurrentStamina >= MaxStamina * 0.2f)
                _isExhausted = false;

            EventBus.Instance?.EmitPlayerStamina(CurrentStamina, MaxStamina);
        }
    }

    public bool TryConsumeStamina(float amount)
    {
        if (CurrentStamina <= 0f || _isExhausted) return false;

        CurrentStamina -= amount;
        if (CurrentStamina <= 0f)
        {
            CurrentStamina = 0f;
            _isExhausted = true;
            _staminaRegenTimer = RegenDelayExhausted;
        }
        else
        {
            _staminaRegenTimer = RegenDelayNormal;
        }

        EventBus.Instance?.EmitPlayerStamina(CurrentStamina, MaxStamina);
        return true;
    }

    public bool TryUseDoceHp()
    {
        if (CurrentDoceHp <= 0 || CurrentHp >= MaxHp) return false;

        CurrentDoceHp--;
        Heal(DoceHpHealAmount);
        EmitDoceHp();
        GD.Print($"[Doce de HP] Usado! Restantes: {CurrentDoceHp}/{MaxDoceHp} | HP: {CurrentHp}/{MaxHp}");
        return true;
    }

    public void RefillDoceHp()
    {
        CurrentDoceHp = MaxDoceHp;
        EmitDoceHp();
        GD.Print($"[Farol] Doce de HP reabastecido ({CurrentDoceHp}/{MaxDoceHp}).");
    }

    public void TakeDamage(float damage)
    {
        if (_isDead)
            return;

        CurrentHp = Mathf.Max(0f, CurrentHp - damage);
        EventBus.Instance?.EmitPlayerHp(CurrentHp, MaxHp);
        if (CurrentHp <= 0f)
        {
            _isDead = true;
            EventBus.Instance?.EmitPlayerDied();
        }
    }

    public void ResetForRespawn()
    {
        _isDead = false;
        _isExhausted = false;
        _staminaRegenTimer = 0f;
        CurrentHp = MaxHp;
        CurrentFp = MaxFp;
        CurrentStamina = MaxStamina;
        CurrentDoceHp = MaxDoceHp;
        BroadcastAll();
    }

    public void Heal(float amount)
    {
        CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
        EventBus.Instance?.EmitPlayerHp(CurrentHp, MaxHp);
    }

    public int ConsumeAllBiomassa()
    {
        int amount = CurrentBiomassa;
        if (amount > 0)
        {
            CurrentBiomassa = 0;
            EventBus.Instance?.EmitPlayerSouls(-amount);
        }
        return amount;
    }

    private void AddBiomassa(int amount)
    {
        CurrentBiomassa += amount;
    }

    public void BroadcastAll()
    {
        EventBus.Instance?.EmitPlayerHp(CurrentHp, MaxHp);
        EventBus.Instance?.EmitPlayerFp(CurrentFp, MaxFp);
        EventBus.Instance?.EmitPlayerStamina(CurrentStamina, MaxStamina);
        EmitDoceHp();
    }

    private void EmitDoceHp()
    {
        EventBus.Instance?.EmitPlayerDoceHp(CurrentDoceHp, MaxDoceHp);
    }
}