using System.Text.Json;
using System.Text.Json.Serialization;

[JsonSerializable(typeof(Progress))]
partial class SaveJson : JsonSerializerContext { }

sealed class SaveFile(string directory)
{
    readonly string path = Path.Combine(directory, "progress.json");
    public bool Failed { get; private set; }

    public static SaveFile ForCurrentUser()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify);
        return new SaveFile(Path.Combine(root, "Slipwire"));
    }

    public Run Load()
    {
        if (!File.Exists(path)) return new Run();
        try
        {
            var data = JsonSerializer.Deserialize(File.ReadAllBytes(path), SaveJson.Default.Progress);
            if (Run.Restore(data) is Run restored) return restored;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Console.Error.WriteLine(ex.Message);
        }
        Failed = true;
        return new Run();
    }

    public void Save(Run run)
    {
        try
        {
            Directory.CreateDirectory(directory);
            // Keep the last complete save in place until its replacement is ready.
            string temp = path + ".tmp";
            File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(run.Snapshot(), SaveJson.Default.Progress));
            File.Move(temp, path, overwrite: true);
            Failed = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(ex.Message);
            Failed = true;
        }
    }
}
