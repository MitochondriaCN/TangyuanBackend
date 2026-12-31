using System.Text.Json.Serialization;

namespace TangyuanBackend.Settings;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SettingsKey
{
    ImageUpload
}
