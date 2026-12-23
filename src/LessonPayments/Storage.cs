using System.Text.Json;

public interface IStateStore
{
    Snapshot? Load();
    void Save(Snapshot state);
}

public sealed class JsonStateStore(string path) : IStateStore
{
    public Snapshot? Load()
    {
        if (!File.Exists(path)) return null;
        var data = JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(path));
        if (data?.Rows == null || data.Notices == null || data.Today == default)
            throw new InvalidDataException("Снимок неполный. Проверьте файл данных.");
        return data;
    }

    public void Save(Snapshot state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp = path + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(state,
                new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, path, overwrite:true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}

public sealed class MemoryStore : IStateStore
{
    Snapshot? state;
    public Snapshot? Load() => state;
    public void Save(Snapshot value) => state = value;
}
