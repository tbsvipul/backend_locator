using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;
using NaviDeals.AdminAPI.DTOs.Tags;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/tags")]
[Authorize]
public class TagsController : ControllerBase
{
    private readonly ITagService _tagService;
    public TagsController(ITagService tagService) => _tagService = tagService;

    [HttpGet]
    [RequirePermission(Permissions.TagsView)]
    public async Task<IActionResult> GetTags([FromQuery] string? type = null)
        => Ok(ApiResponse<List<TagDetailDto>>.Ok(await _tagService.GetTagsAsync(type)));

    /// GET /api/v1/tags/{tagId}
    [HttpGet("{tagId:guid}")]
    [RequirePermission(Permissions.TagsView)]
    public async Task<IActionResult> GetTag(Guid tagId)
        => Ok(ApiResponse<TagDetailDto>.Ok(await _tagService.GetTagAsync(tagId)));

    /// POST /api/v1/tags
    [HttpPost]
    [RequirePermission(Permissions.TagsCreate)]
    public async Task<IActionResult> CreateTag([FromBody] CreateTagRequestDto dto)
    {
        var result = await _tagService.CreateTagAsync(dto);
        return Created("", ApiResponse<TagDetailDto>.Ok(result));
    }

    /// PUT /api/v1/tags/{tagId}
    [HttpPut("{tagId:guid}")]
    [RequirePermission(Permissions.TagsEdit)]
    public async Task<IActionResult> UpdateTag(Guid tagId, [FromBody] UpdateTagRequestDto dto)
    {
        await _tagService.UpdateTagAsync(tagId, dto);
        return NoContent();
    }

    /// DELETE /api/v1/tags/{tagId}
    [HttpDelete("{tagId:guid}")]
    [RequirePermission(Permissions.TagsDelete)]
    public async Task<IActionResult> DeleteTag(Guid tagId)
    {
        await _tagService.DeleteTagAsync(tagId);
        return NoContent();
    }
}
