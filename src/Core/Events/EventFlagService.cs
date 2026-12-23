using System;
using System.Collections.Generic;

namespace AshesOfTheCrown.Core.Events;

public sealed class EventFlagService
{
    private readonly HashSet<int> _activeFlags = new();

    public event Action<int, bool>? OnFlagChanged;

    public bool GetFlag(int flagId) => _activeFlags.Contains(flagId);

    public void SetFlag(int flagId, bool value = true)
    {
        bool changed = value ? _activeFlags.Add(flagId) : _activeFlags.Remove(flagId);
        if (changed)
        {
            OnFlagChanged?.Invoke(flagId, value);
        }
    }

    public int[] ExportFlags()
    {
        var result = new int[_activeFlags.Count];
        _activeFlags.CopyTo(result);
        return result;
    }

    public void ImportFlags(IEnumerable<int> flags)
    {
        _activeFlags.Clear();
        foreach (int flag in flags)
        {
            _activeFlags.Add(flag);
        }
    }
}