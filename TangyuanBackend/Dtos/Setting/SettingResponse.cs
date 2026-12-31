using System.Text.Json;

namespace TangyuanBackend.Dtos.Setting;

public record SettingResponse(string Key, JsonElement Value);
