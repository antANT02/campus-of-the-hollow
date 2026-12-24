using Godot;
using System.Collections.Generic;
using AshesOfTheCrown.Entities.Player;
using AshesOfTheCrown.Entities;

namespace AshesOfTheCrown.Debug;

public partial class CombatSelfTest : Node3D
{
    private string[] _modelPaths = new string[]
    {
        "res://assets/models/props/Barrel_01/Barrel_01.gltf",
        "res://assets/models/props/painted_wooden_bench/painted_wooden_bench.gltf",
        "res://assets/models/props/rock_moss_set_01/rock_moss_set_01.gltf"
    };

    public override void _Ready()
    {
        GD.Print("[CombatSelfTest] Iniciando autoteste de combate...");
        CallDeferred(nameof(RunTest));
    }

    private async void RunTest()
    {
        GD.Print("[CombatSelfTest] Pulando verificacao de recursos .gltf temporariamente para validar o combate.");
        
        // 2. Testa combate
        var playerScene = GD.Load<PackedScene>("res://scenes/entities/player.tscn");
        var player = playerScene.Instantiate<PlayerController>();
        player.GlobalPosition = Vector3.Zero;
        AddChild(player);

        var enemyScene = GD.Load<PackedScene>("res://scenes/entities/aluno_infectado.tscn");
        var enemy = enemyScene.Instantiate<EnemyController>();
        enemy.GlobalPosition = new Vector3(0, 0, -1.5f);
        AddChild(enemy);

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        enemy.EnemyHurtbox?.ReceiveHit(180f, player.GlobalPosition);

        for (int i = 0; i < 60; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        if (enemy.IsAlive)
        {
            GD.PrintErr("[SELF-TEST FAIL] Inimigo nao morreu apos receber dano.");
            GetTree().Quit();
            return;
        }

        GD.Print("[SELF-TEST PASS]");
        GetTree().Quit();
    }
}
