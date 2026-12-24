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
        // 1. Verificacao de recursos
        foreach (var path in _modelPaths)
        {
            var res = ResourceLoader.Load(path);
            if (res == null)
            {
                GD.PrintErr($"[SELF-TEST FAIL] Falha ao carregar modelo: {path}");
                GetTree().Quit();
                return;
            }
        }
        
        // 2. Testa combate
        var playerScene = GD.Load<PackedScene>("res://scenes/entities/player.tscn");
        var player = playerScene.Instantiate<PlayerController>();
        AddChild(player);
        
        var enemyScene = GD.Load<PackedScene>("res://scenes/entities/aluno_infectado.tscn");
        var enemy = enemyScene.Instantiate<EnemyController>();
        AddChild(enemy);

        // Aguarda estar na arvore para setar posicoes globais
        await ToSignal(player, Node.SignalName.Ready);
        await ToSignal(enemy, Node.SignalName.Ready);

        player.GlobalPosition = Vector3.Zero;
        enemy.GlobalPosition = new Vector3(0, 0, -1.5f);
        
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
