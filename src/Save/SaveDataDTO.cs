using System;

namespace AshesOfTheCrown.Save;

[Serializable]
public sealed class SaveDataDTO
{
    public int SchemaVersion { get; set; } = 1;
    public long TimestampUtc { get; set; }

    public string CurrentZonePath { get; set; } = string.Empty;
    public float[] PlayerPosition { get; set; } = new float[3];
    public float PlayerYaw { get; set; }
    public float CurrentHp { get; set; }
    public float CurrentFp { get; set; }
    public bool IsEmbered { get; set; }
    public int CurrentSouls { get; set; }
    public string LastBonfireId { get; set; } = string.Empty;

    public bool HasBloodstain { get; set; }
    public int BloodstainSouls { get; set; }
    public float[] BloodstainPosition { get; set; } = new float[3];

    public int[] EventFlags { get; set; } = Array.Empty<int>();
}