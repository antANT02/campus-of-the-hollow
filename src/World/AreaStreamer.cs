using Godot;
using System.Collections.Generic;

namespace AshesOfTheCrown.World;

public partial class AreaStreamer : Node3D
{
    [Export] public Node3D WorldContainer { get; set; } = null!;
    private readonly Dictionary<string, Node3D> _loadedZones = new();
    private readonly HashSet<string> _loadingPaths = new();

    public void PreloadZoneAsync(string scenePath)
    {
        if (_loadedZones.ContainsKey(scenePath) || _loadingPaths.Contains(scenePath))
            return;

        Error err = ResourceLoader.LoadThreadedRequest(scenePath, useSubThreads: true);
        if (err == Error.Ok)
            _loadingPaths.Add(scenePath);
    }

    public override void _Process(double delta)
    {
        if (_loadingPaths.Count == 0) return;

        var completed = new List<string>();
        foreach (string path in _loadingPaths)
        {
            var status = ResourceLoader.LoadThreadedGetStatus(path);
            if (status == ResourceLoader.ThreadLoadStatus.Loaded)
            {
                var packed = (PackedScene)ResourceLoader.LoadThreadedGet(path);
                var instance = packed.Instantiate<Node3D>();
                WorldContainer.AddChild(instance);
                _loadedZones[path] = instance;
                completed.Add(path);
            }
            else if (status == ResourceLoader.ThreadLoadStatus.Failed)
            {
                GD.PushError($"[AreaStreamer] Falha ao carregar zona: {path}");
                completed.Add(path);
            }
        }

        foreach (string path in completed)
            _loadingPaths.Remove(path);
    }

    public void UnloadZone(string scenePath)
    {
        if (_loadedZones.TryGetValue(scenePath, out var zone))
        {
            zone.QueueFree();
            _loadedZones.Remove(scenePath);
        }
    }
}