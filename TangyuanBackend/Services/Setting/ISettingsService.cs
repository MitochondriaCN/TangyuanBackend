using System.Text.Json;
using TangyuanBackend.Settings;

namespace TangyuanBackend.Services.Setting;

public interface ISettingsService
{
    Task<T> GetAsync<T>(SettingsKey key, T fallback, CancellationToken cancellationToken = default);

    Task SetAsync<T>(SettingsKey key, T value, CancellationToken cancellationToken = default);

    Task<JsonElement> GetWithDefaultAsync(SettingsKey key, CancellationToken cancellationToken = default);
}
