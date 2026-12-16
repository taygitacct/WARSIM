using System.Text.Json;
using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.Persistence;

public sealed class SaveManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    private readonly string _savePath;

    public SaveManager(string? savePath = null)
    {
        var saveDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WarSimBettor");

        Directory.CreateDirectory(saveDirectory);
        _savePath = savePath ?? Path.Combine(saveDirectory, "save_data.json");
    }

    public SaveData Load()
    {
        if (!File.Exists(_savePath))
        {
            return new SaveData();
        }

        var json = File.ReadAllText(_savePath);
        return JsonSerializer.Deserialize<SaveData>(json, JsonOptions) ?? new SaveData();
    }

    public void Save(SaveData saveData)
    {
        var json = JsonSerializer.Serialize(saveData, JsonOptions);
        var temporaryPath = _savePath + ".tmp";
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, _savePath, overwrite: true);
    }
}
