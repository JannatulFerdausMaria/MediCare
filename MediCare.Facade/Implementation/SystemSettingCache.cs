namespace MediCare.Facade.Implementation;

/// <summary>
/// Keeps the active setting values in memory (one copy for the whole app, registered as singleton),
/// so pages do not read the SystemSetting table on every request.
/// Cleared at once when a setting is saved on the screen; otherwise reloaded every SettingRules.CacheSeconds.
/// </summary>
public sealed class SystemSettingCache
{
    private readonly object _lock = new();
    private IReadOnlyDictionary<string, string?>? _values;
    private DateTime _loadedAt;

    public IReadOnlyDictionary<string, string?>? Get(int maxAgeSeconds)
    {
        lock (_lock)
        {
            if (_values is null || (DateTime.UtcNow - _loadedAt).TotalSeconds > maxAgeSeconds)
            {
                return null;
            }

            return _values;
        }
    }

    public void Set(IReadOnlyDictionary<string, string?> values)
    {
        lock (_lock)
        {
            _values = values;
            _loadedAt = DateTime.UtcNow;
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _values = null;
        }
    }
}
