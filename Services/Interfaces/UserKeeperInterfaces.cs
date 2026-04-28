using NaviDeals.AdminAPI.DTOs.Users;
using NaviDeals.AdminAPI.DTOs.Keepers;
using NaviDeals.AdminAPI.DTOs.Common;
using System.IO;

namespace NaviDeals.AdminAPI.Services.Interfaces;

public interface IUserService
{
    Task<PagedResponse<UserDetailDto>> GetUsersAsync(UserListQueryDto query);
    Task<UserDetailDto> GetUserDetailAsync(Guid userId);
    Task<UserActivityDto> GetUserActivityAsync(Guid userId);
    Task<PagedResponse<LoginHistoryItemDto>> GetLoginHistoryAsync(Guid userId, PaginationParams paging);
    Task UpdateStatusAsync(Guid userId, UpdateStatusRequestDto dto);
    Task ForcePasswordResetAsync(Guid userId);
    Task Reset2FAAsync(Guid userId);
    Task TerminateSessionsAsync(Guid userId);
    Task SuspendUserAsync(Guid userId, SuspendUserRequestDto dto);
    Task BanUserAsync(Guid userId, BanUserRequestDto dto);
    Task SendWarningAsync(Guid userId, WarnUserRequestDto dto);
    Task BulkActionAsync(BulkActionRequestDto dto);
    Task ExportToCsvToStreamAsync(Stream outputStream, UserListQueryDto query);
    Task ConvertRoleAsync(Guid userId, ConvertRoleRequestDto dto);
    Task UnbanUserAsync(Guid userId);
    Task UnsuspendUserAsync(Guid userId);
}


public interface IKeeperService
{
    Task<object> GetPendingKeepersAsync(object query);
    Task<object> GetPendingKeeperDetailAsync(Guid keeperId);
    Task ApproveKeeperAsync(Guid keeperId, ApproveKeeperDto dto);
    Task RejectKeeperAsync(Guid keeperId, RejectKeeperDto dto);
    Task RequestMoreInfoAsync(Guid keeperId, RequestInfoDto dto);
    Task HoldApplicationAsync(Guid keeperId, HoldApplicationDto dto);
    Task VerifyDocumentAsync(Guid keeperId, Guid docId, VerifyDocumentDto dto);
    Task<object> GetVerifiedKeepersAsync(object query);
    Task<object> GetKeeperDetailAsync(Guid keeperId);
    Task SuspendKeeperAsync(Guid keeperId, SuspendKeeperDto dto);
    Task ScheduleAuditAsync(Guid keeperId, ScheduleAuditDto dto);
}
