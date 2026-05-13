using System;
using System.Collections.Generic;

public interface ISettingsStorageStrategy
{
    void Save(Dictionary<string, object> settings);
    Dictionary<string, object> Load();
}

public class JsonStorageStrategy : ISettingsStorageStrategy
{
    private readonly string _filePath;

    public JsonStorageStrategy(string filePath)
    {
        _filePath = filePath;
    }

    public void Save(Dictionary<string, object> settings)
    {
        Console.WriteLine($"Saving to {_filePath}...");
    }

    public Dictionary<string, object> Load()
    {
        Console.WriteLine($"Loading from {_filePath}...");
        return new Dictionary<string, object>
        {
            { "Theme", "Dark" },
            { "Volume", 80 }
        };
    }
}

public sealed class UserSettingsContext
{
    private static readonly Lazy<UserSettingsContext> _instance =
        new Lazy<UserSettingsContext>(() => new UserSettingsContext());

    private Dictionary<string, object> _settings = new Dictionary<string, object>();
    private ISettingsStorageStrategy? _storageStrategy;
    private bool _isInitialized = false;

    public event Action<string, object>? OnSettingChanged;

    private UserSettingsContext() { }

    public static UserSettingsContext Instance => _instance.Value;

    public void Initialize(ISettingsStorageStrategy strategy)
    {
        if (_isInitialized) return;

        _storageStrategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
        _settings = _storageStrategy.Load() ?? new Dictionary<string, object>();
        _isInitialized = true;
    }

    public T? GetValue<T>(string key, T? defaultValue = default)
    {
        if (_settings.TryGetValue(key, out var value) && value != null)
        {
            try
            {
                return (T)Convert.ChangeType(value, typeof(T));
            }
            catch
            {
                return defaultValue;
            }
        }
        return defaultValue;
    }

    public void SetValue(string key, object value)
    {
        if (Validate(key, value))
        {
            _settings[key] = value;
            OnSettingChanged?.Invoke(key, value);
        }
    }

    private bool Validate(string key, object value)
    {
        switch (key)
        {
            case "Volume":
                if (value is int vol) return vol >= 0 && vol <= 100;
                return false;
            case "Theme":
                return value is string t && (t == "Light" || t == "Dark");
            default:
                return true;
        }
    }

    public void Persist()
    {
        _storageStrategy?.Save(_settings);
    }
}

class Program
{
    static void Main()
    {
        var settings = UserSettingsContext.Instance;
        settings.Initialize(new JsonStorageStrategy("config.json"));

        settings.OnSettingChanged += (key, val) =>
        {
            Console.WriteLine($"Event: {key} updated to {val}");
        };

        settings.SetValue("Theme", "Light");
        settings.SetValue("Volume", 45);

        settings.Persist();
    }
}