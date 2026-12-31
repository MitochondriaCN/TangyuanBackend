namespace TangyuanBackend.Dtos.Auth;

public record CapabilitiesResponse(IReadOnlyDictionary<string, bool> Capabilities);
