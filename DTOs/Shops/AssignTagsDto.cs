using System.ComponentModel.DataAnnotations;

namespace NaviDeals.AdminAPI.DTOs.Shops;

public class AssignTagsDto
{
    [Required]
    public List<Guid> TagIds { get; set; } = new();
}
