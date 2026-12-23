using System.Collections.Generic;
using Godot;

namespace AshesOfTheCrown.Core.Input;

public sealed class InputBuffer
{
    private readonly float _bufferDuration;
    private readonly Dictionary<string, float> _timers = new();

    public InputBuffer(float bufferDurationSeconds = 0.18f)
    {
        _bufferDuration = bufferDurationSeconds;
    }

    public void RegisterAction(string actionName)
    {
        _timers[actionName] = _bufferDuration;
    }

    public void Tick(double delta)
    {
        if (_timers.Count == 0) return;

        var keys = new List<string>(_timers.Keys);
        foreach (string key in keys)
        {
            _timers[key] -= (float)delta;
            if (_timers[key] <= 0f)
                _timers.Remove(key);
        }
    }

    public bool Consume(string actionName)
    {
        if (_timers.ContainsKey(actionName))
        {
            _timers.Remove(actionName);
            return true;
        }
        return false;
    }

    public bool HasBuffered(string actionName) => _timers.ContainsKey(actionName);
    public void Clear() => _timers.Clear();
}