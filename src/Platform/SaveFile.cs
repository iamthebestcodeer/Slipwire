using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

[JsonSerializable(typeof(Progress))]
partial class SaveJson : JsonSerializerContext { }

// Where progress.json lives: a file on desktop, or a key-value store such as browser localStorage.
interface ISaveStore
{
    byte[]? Read();
    void Write(byte[] data);
}

sealed class FileStore(string directory) : ISaveStore
{
    readonly string path = Path.Combine(directory, "progress.json");

    public byte[]? Read() => File.Exists(path) ? File.ReadAllBytes(path) : null;

    public void Write(byte[] data)
    {
        Directory.CreateDirectory(directory);
        // Keep the last complete save in place until its replacement is ready.
        string temp = path + ".tmp";
        File.WriteAllBytes(temp, data);
        File.Move(temp, path, overwrite: true);
    }
}

sealed class TextStore(Func<string?> read, Action<string> write) : ISaveStore
{
    public byte[]? Read() => read() is string text ? Encoding.UTF8.GetBytes(text) : null;
    public void Write(byte[] data) => write(Encoding.UTF8.GetString(data));
}

sealed class SaveFile(ISaveStore store)
{
    public bool Failed { get; private set; }

    public SaveFile(string directory) : this(new FileStore(directory)) { }

    public static SaveFile ForCurrentUser()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify);
        return new SaveFile(Path.Combine(root, "Slipwire"));
    }

    public Run Load()
    {
        try
        {
            if (store.Read() is not byte[] bytes) return new Run();
            var data = JsonSerializer.Deserialize(bytes, SaveJson.Default.Progress);
            if (Run.Restore(data) is Run restored) return restored;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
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
            store.Write(JsonSerializer.SerializeToUtf8Bytes(run.Snapshot(), SaveJson.Default.Progress));
            Failed = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Console.Error.WriteLine(ex.Message);
            Failed = true;
        }
    }
}
