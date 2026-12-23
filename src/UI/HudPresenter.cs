using Godot;
using AshesOfTheCrown.Core;
using AshesOfTheCrown.Entities;

namespace AshesOfTheCrown.UI;

public partial class HudPresenter : CanvasLayer
{
    [Export] public ProgressBar HpBar { get; set; } = null!;
    [Export] public ProgressBar FpBar { get; set; } = null!;
    [Export] public ProgressBar StaminaBar { get; set; } = null!;
    [Export] public Label BiomassaLabel { get; set; } = null!;
    [Export] public Label DeathLabel { get; set; } = null!;
    [Export] public Label EquippedItemLabel { get; set; } = null!;

    private int _biomassaTotal;

    public override void _Ready()
    {
        if (EventBus.Instance == null) return;

        EventBus.Instance.OnPlayerHpChanged += UpdateHp;
        EventBus.Instance.OnPlayerFpChanged += UpdateFp;
        EventBus.Instance.OnPlayerStaminaChanged += UpdateStamina;
        EventBus.Instance.OnPlayerSoulsChanged += AddBiomassa;
        EventBus.Instance.OnPlayerDied += ShowDeath;
        EventBus.Instance.OnBonfireRested += ClearDeath;
        EventBus.Instance.OnPlayerDoceHpChanged += UpdateDoceHp;

        if (BiomassaLabel != null)
            BiomassaLabel.Text = "Biomassa: 0";

        if (EquippedItemLabel != null)
            EquippedItemLabel.Text = "Equipado: Espada Antiga / Doce de HP";

        if (DeathLabel != null)
            DeathLabel.Text = "";

        ShowFullBars();
        CallDeferred(nameof(RefreshFromStats));
    }

    public override void _ExitTree()
    {
        if (EventBus.Instance == null) return;

        EventBus.Instance.OnPlayerHpChanged -= UpdateHp;
        EventBus.Instance.OnPlayerFpChanged -= UpdateFp;
        EventBus.Instance.OnPlayerStaminaChanged -= UpdateStamina;
        EventBus.Instance.OnPlayerSoulsChanged -= AddBiomassa;
        EventBus.Instance.OnPlayerDied -= ShowDeath;
        EventBus.Instance.OnBonfireRested -= ClearDeath;
        EventBus.Instance.OnPlayerDoceHpChanged -= UpdateDoceHp;
    }

    private void UpdateHp(float current, float max)
    {
        if (HpBar == null) return;
        HpBar.MaxValue = max;
        HpBar.Value = current;
    }

    private void UpdateFp(float current, float max)
    {
        if (FpBar == null) return;
        FpBar.MaxValue = max;
        FpBar.Value = current;
    }

    private void UpdateStamina(float current, float max)
    {
        if (StaminaBar == null) return;
        StaminaBar.MaxValue = max;
        StaminaBar.Value = current;
    }

    private void UpdateDoceHp(int current, int max)
    {
        if (max <= 0 || current < 0)
            return;
    }

    private void ShowFullBars()
    {
        UpdateHp(1f, 1f);
        UpdateFp(1f, 1f);
        UpdateStamina(1f, 1f);
    }

    private void RefreshFromStats()
    {
        StatsComponent stats = FindStats(GetTree().Root);
        if (stats == null)
            return;

        UpdateHp(stats.CurrentHp, stats.MaxHp);
        UpdateFp(stats.CurrentFp, stats.MaxFp);
        UpdateStamina(stats.CurrentStamina, stats.MaxStamina);
        UpdateDoceHp(stats.CurrentDoceHp, stats.MaxDoceHp);
    }

    private static StatsComponent FindStats(Node node)
    {
        if (node is StatsComponent stats)
            return stats;

        foreach (Node child in node.GetChildren())
        {
            StatsComponent found = FindStats(child);
            if (found != null)
                return found;
        }

        return null;
    }

    private void ShowDeath()
    {
        GD.Print("[HUD] VOCÊ MORREU");
        if (DeathLabel != null)
            DeathLabel.Text = "VOCÊ MORREU";
    }

    private void ClearDeath(string farolId)
    {
        if (DeathLabel != null)
            DeathLabel.Text = "";
    }

    private void AddBiomassa(int amount)
    {
        _biomassaTotal += amount;
        if (BiomassaLabel != null)
            BiomassaLabel.Text = $"Biomassa: {_biomassaTotal}";
    }
}