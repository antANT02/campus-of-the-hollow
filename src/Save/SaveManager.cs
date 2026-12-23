using Godot;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AshesOfTheCrown.Save;

public sealed class SaveManager
{
    private const string SavePath = "user://slot_01.sav";
    private const string TempPath = "user://slot_01.sav.tmp";
    private const string HashPath = "user://slot_01.sha256";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = false
    };

    public void SaveAtomic(SaveDataDTO data)
    {
        data.TimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(data, JsonOpts);
        string checksum = ComputeSha256(payload);

        using (var tmpFile = FileAccess.Open(TempPath, FileAccess.ModeFlags.Write))
        {
            tmpFile.StoreBuffer(payload);
            tmpFile.Flush();
        }

        using (var hashFile = FileAccess.Open(HashPath, FileAccess.ModeFlags.Write))
        {
            hashFile.StoreString(checksum);
        }

        using var dir = DirAccess.Open("user://");
        dir?.Rename("slot_01.sav.tmp", "slot_01.sav");
        GD.Print($"[SaveManager] Save gravado com sucesso! Hash: {checksum[..8]}...");
    }

    public SaveDataDTO? LoadVerified()
    {
        if (!FileAccess.FileExists(SavePath) || !FileAccess.FileExists(HashPath))
            return null;

        byte[] payload = FileAccess.GetFileAsBytes(SavePath);
        string storedHash = FileAccess.GetFileAsString(HashPath).Trim();

        if (!string.Equals(ComputeSha256(payload), storedHash, StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("[SaveManager] Checksum inválido! Save corrompido.");
            return null;
        }

        return JsonSerializer.Deserialize<SaveDataDTO>(payload, JsonOpts);
    }

    private static string ComputeSha256(byte[] data)
    {
        byte[] hash = SHA256.HashData(data);
        var sb = new StringBuilder(hash.Length * 2);
        foreach (byte b in hash) sb.Append(b.ToString("x2"));
        return sb.ToString();
    }
}