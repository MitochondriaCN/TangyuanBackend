using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TangyuanBackend.Dtos.PhiloTaxis;
using TangyuanBackend.Dtos.Post;
using TangyuanBackend.Services.PhiloTaxis;

namespace TangyuanBackend.Controllers;

[ApiController]
[Route("philotaxis")]
public class PhiloTaxisController(IPhiloTaxisService philoTaxisService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("recommend")]
    public async Task<ActionResult<IReadOnlyList<PostResponse>>> Recommend(
        [FromBody] RecommendPostsRequest request,
        CancellationToken cancellationToken) =>
        Ok(await philoTaxisService.RecommendAsync(request, cancellationToken));

    [AllowAnonymous]
    [HttpGet("week/{weeksAgo:int}")]
    public async Task<ActionResult<IReadOnlyList<PostResponse>>> GetByWeek(
        [FromRoute] [Range(0, 520, ErrorMessage = "周偏移量必须在 0 到 520 之间。")] int weeksAgo,
        [FromQuery] int? sectionId = null,
        [FromQuery] [Range(1, 50, ErrorMessage = "推荐条数必须在 1 到 50 之间。")] int count = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await philoTaxisService.GetByWeekAsync(weeksAgo, sectionId, count, cancellationToken));
}
