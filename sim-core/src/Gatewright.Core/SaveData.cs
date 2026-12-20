using System.Text.Json;
namespace Gatewright.Core;

/// <summary>Run + meta save (C# addition, python has no persistence). JSON with fields.</summary>
public static class SaveData
{
    static readonly JsonSerializerOptions Opt = new() { IncludeFields = true };
    public static string Save(GameState g) => JsonSerializer.Serialize(g, Opt);
    public static GameState Load(string json, GatewrightParams p, EraParams e)
    {
        var g = JsonSerializer.Deserialize<GameState>(json, Opt)!; g.P = p; g.E = e; return g;
    }
}
