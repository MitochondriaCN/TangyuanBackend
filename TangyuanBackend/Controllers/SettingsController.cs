using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TangyuanBackend.Authorization;
using TangyuanBackend.Dtos.Setting;
using TangyuanBackend.Services.Setting;
using TangyuanBackend.Settings;

namespace TangyuanBackend.Controllers;

[ApiController]
[Route("settings")]
[Authorize(Policy = Policies.Admin)]
public class SettingsController(ISettingsService settingsService) : ControllerBase
{
    [HttpGet("{key}")]
    public async Task<ActionResult<SettingResponse>> Get(
        [FromRoute] SettingsKey key,
        CancellationToken cancellationToken)
    {
        var value = await settingsService.GetWithDefaultAsync(key, cancellationToken);
        return Ok(new SettingResponse(key.ToString(), value));
    }

    [HttpPut("{key}")]
    public async Task<ActionResult<SettingResponse>> Set(
        [FromRoute] SettingsKey key,
        [FromBody] UpdateSettingRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Value.ValueKind != JsonValueKind.Object)
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "配置值必须是 JSON 对象。");

        await settingsService.SetAsync(key, request.Value, cancellationToken);

        var value = await settingsService.GetWithDefaultAsync(key, cancellationToken);
        return Ok(new SettingResponse(key.ToString(), value));
    }
}
