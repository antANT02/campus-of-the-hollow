using Godot;
using AshesOfTheCrown.Core;
using AshesOfTheCrown.Entities.Player;

namespace AshesOfTheCrown.World;

public partial class BiomassaDrop : Area3D
{
    [Export] public int BiomassaAmount { get; set; }

    private PlayerController? _playerNearby;

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
        BodyExited += OnBodyExited;

        if (GetNodeOrNull<CollisionShape3D>("CollisionShape3D") == null)
        {
            var colShape = new CollisionShape3D();
            var sphere = new SphereShape3D();
            sphere.Radius = 1.2f;
            colShape.Shape = sphere;
            AddChild(colShape);
        }

        if (GetNodeOrNull<MeshInstance3D>("MeshInstance3D") == null)
        {
            var meshInst = new MeshInstance3D();
            var sphereMesh = new SphereMesh();
            sphereMesh.Radius = 0.35f;
            sphereMesh.Height = 0.7f;
            meshInst.Mesh = sphereMesh;

            var mat = new StandardMaterial3D();
            mat.AlbedoColor = new Color(0.15f, 0.85f, 0.45f);
            mat.EmissionEnabled = true;
            mat.Emission = new Color(0.2f, 1.0f, 0.5f);
            mat.EmissionEnergyMultiplier = 4.0f;
            meshInst.MaterialOverride = mat;

            AddChild(meshInst);
        }

        if (GetNodeOrNull<OmniLight3D>("OmniLight3D") == null)
        {
            var light = new OmniLight3D();
            light.LightColor = new Color(0.2f, 1.0f, 0.5f);
            light.LightEnergy = 2.5f;
            light.OmniRange = 5.0f;
            AddChild(light);
        }
    }

    private void OnBodyEntered(Node3D body)
    {
        if (body is PlayerController player)
        {
            _playerNearby = player;
            GD.Print($"[Biomassa] Pressione E para recuperar {BiomassaAmount} de Biomassa.");
        }
    }

    private void OnBodyExited(Node3D body)
    {
        if (body == _playerNearby)
        {
            _playerNearby = null;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_playerNearby == null) return;

        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.E)
        {
            EventBus.Instance?.EmitPlayerSouls(BiomassaAmount);
            GD.Print($"[Biomassa] {BiomassaAmount} de Biomassa recuperada com sucesso!");
            QueueFree();
        }
    }
}
