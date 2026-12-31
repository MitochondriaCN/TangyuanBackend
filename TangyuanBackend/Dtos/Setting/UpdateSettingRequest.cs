using System.Text.Json;

namespace TangyuanBackend.Dtos.Setting;

public record UpdateSettingRequest(JsonElement Value);
