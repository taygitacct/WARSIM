using System.Text.Json;
using WarSimBettor.Core.Economy;
using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.Data;

public sealed class DataLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    public IReadOnlyList<Country> LoadCountries(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<List<Country>>(json, JsonOptions) ?? [];
    }

    public IReadOnlyList<UnitDefinition> LoadUnits(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<List<UnitDefinition>>(json, JsonOptions) ?? [];
    }

    public IReadOnlyList<Intervention> LoadInterventions(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<List<Intervention>>(json, JsonOptions) ?? [];
    }
}
