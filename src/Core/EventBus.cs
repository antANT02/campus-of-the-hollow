using Godot;
using System;
using AshesOfTheCrown.Core.Events;

namespace AshesOfTheCrown.Core;

public partial class EventBus : Node
{
    public static EventBus Instance { get; private set; } = null!;
    public EventFlagService Flags { get; } = new();

    // Combate & Jogador
    public event Action<float, float>? OnPlayerHpChanged;
    public event Action<float, float>? OnPlayerFpChanged;
    public event Action<float, float>? OnPlayerStaminaChanged;
    public event Action<int>? OnPlayerSoulsChanged;
    public event Action<bool>? OnPlayerEmberChanged;
    public event Action? OnPlayerDied;
    public event Action<int, int> OnPlayerDoceHpChanged;
    public event Action<bool>? OnPlayerRestingChanged;

    public bool IsPlayerRestingAtFarol { get; private set; }

    public void SetPlayerResting(bool resting)
    {
        if (IsPlayerRestingAtFarol == resting) return;
        IsPlayerRestingAtFarol = resting;
        OnPlayerRestingChanged?.Invoke(resting);
    }

    // Mundo & Progressão
    public event Action<string>? OnBonfireRested;
    public event Action<string>? OnBannerTriggered;

    public override void _EnterTree()
    {
        if (Instance != null)
        {
            QueueFree();
            return;
        }
        Instance = this;
        GD.Print("[EventBus] Inicializado com sucesso.");
    }

    public void EmitPlayerHp(float current, float max) => OnPlayerHpChanged?.Invoke(current, max);
    public void EmitPlayerFp(float current, float max) => OnPlayerFpChanged?.Invoke(current, max);
    public void EmitPlayerStamina(float current, float max) => OnPlayerStaminaChanged?.Invoke(current, max);
    public void EmitPlayerSouls(int total) => OnPlayerSoulsChanged?.Invoke(total);
    public void EmitPlayerEmber(bool embered) => OnPlayerEmberChanged?.Invoke(embered);
    public void EmitPlayerDied() => OnPlayerDied?.Invoke();
    public void EmitPlayerDoceHp(int current, int max) => OnPlayerDoceHpChanged?.Invoke(current, max);
    public void EmitBonfireRested(string id) => OnBonfireRested?.Invoke(id);
    public void EmitBanner(string text) => OnBannerTriggered?.Invoke(text);
}