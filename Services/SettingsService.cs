using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.Data.Interfaces;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Settings;
using NaviDeals.AdminAPI.DTOs.System;
using NaviDeals.AdminAPI.Helpers;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Services.Interfaces;

namespace NaviDeals.AdminAPI.Services;

public class SettingsService : ISettingsService
{
    private readonly AppDbContext _db;
    private readonly IRepository<AdminAccount> _adminRepo;
    private readonly IRepository<PlatformRule> _ruleRepo;
    private readonly IAdminAuthService _adminAuthService;

    public SettingsService(
        AppDbContext db,
        IRepository<AdminAccount> adminRepo,
        IRepository<PlatformRule> ruleRepo,
        IAdminAuthService adminAuthService)
    {
        _db = db;
        _adminRepo = adminRepo;
        _ruleRepo = ruleRepo;
        _adminAuthService = adminAuthService;
    }

    public async Task<object> GetSettingsAsync(CancellationToken ct = default)
    {
        var rules = await _ruleRepo.Query().Where(r => r.Group == "General").ToListAsync(ct);
        var settings = rules.ToDictionary(rule => rule.Key, rule => rule.Value, StringComparer.OrdinalIgnoreCase);

        return new
        {
            baseUrl = GetRuleValue(settings, nameof(SystemConfigDto.BaseUrl)),
            firebaseProjectId = GetRuleValue(settings, nameof(SystemConfigDto.FirebaseProjectId)),
            apiVersion = GetRuleValue(settings, nameof(SystemConfigDto.ApiVersion), "v1"),
            environment = GetRuleValue(settings, nameof(SystemConfigDto.Environment), "Production"),
            externalServices = DeserializeExternalServices(GetRuleValue(settings, nameof(SystemConfigDto.ExternalServices), "{}"))
        };
    }

    public async Task UpdateSettingsAsync(UpdateSettingsDto dto, CancellationToken ct = default)
    {
        var settings = dto.Config ?? throw new ArgumentException("Config payload is required.");

        await UpsertRuleAsync("General", nameof(SystemConfigDto.BaseUrl), settings.BaseUrl, "Base URL", ct);
        await UpsertRuleAsync("General", nameof(SystemConfigDto.FirebaseProjectId), settings.FirebaseProjectId, "Firebase project ID", ct);
        await UpsertRuleAsync("General", nameof(SystemConfigDto.ApiVersion), settings.ApiVersion, "API version", ct);
        await UpsertRuleAsync("General", nameof(SystemConfigDto.Environment), settings.Environment, "Application environment", ct);
        await UpsertRuleAsync(
            "General",
            nameof(SystemConfigDto.ExternalServices),
            JsonSerializer.Serialize(settings.ExternalServices ?? new Dictionary<string, string>()),
            "External service settings",
            ct);

        await _ruleRepo.SaveChangesAsync(ct);
    }

    public async Task<object> GetSecuritySettingsAsync(CancellationToken ct = default)
    {
        var rules = await _ruleRepo.Query().Where(r => r.Group == "Security").ToListAsync(ct);
        var settings = rules.ToDictionary(rule => rule.Key, rule => rule.Value, StringComparer.OrdinalIgnoreCase);

        return new
        {
            enforce2FA = bool.TryParse(GetRuleValue(settings, nameof(UpdateSecurityDto.Enforce2FA), "false"), out var enforce2Fa) && enforce2Fa,
            passwordExpirationDays = int.TryParse(GetRuleValue(settings, nameof(UpdateSecurityDto.PasswordExpirationDays), "90"), out var passwordDays) ? passwordDays : 90
        };
    }

    public async Task UpdateSecuritySettingsAsync(UpdateSecurityDto dto, CancellationToken ct = default)
    {
        await UpsertRuleAsync("Security", nameof(UpdateSecurityDto.Enforce2FA), dto.Enforce2FA.ToString(), "Require 2FA for admins", ct);
        await UpsertRuleAsync("Security", nameof(UpdateSecurityDto.PasswordExpirationDays), dto.PasswordExpirationDays.ToString(), "Admin password expiration", ct);
        await _ruleRepo.SaveChangesAsync(ct);
    }

    public async Task<PagedResponse<AdminListItemDto>> GetAdminsAsync(AdminListQueryDto query, CancellationToken ct = default)
    {
        var adminsQuery = _adminRepo.Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            adminsQuery = adminsQuery.Where(a =>
                a.Email.ToLower().Contains(search) ||
                a.FirstName.ToLower().Contains(search) ||
                a.LastName.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            adminsQuery = adminsQuery.Where(a => a.Role == query.Role.ToLower());
        }

        if (query.IsActive.HasValue)
        {
            adminsQuery = adminsQuery.Where(a => a.IsActive == query.IsActive.Value);
        }

        var totalCount = await adminsQuery.CountAsync(ct);
        var admins = await adminsQuery
            .OrderBy(a => a.FirstName)
            .ThenBy(a => a.LastName)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(a => new AdminListItemDto
            {
                AdminId = a.AdminId,
                Email = a.Email,
                FirstName = a.FirstName,
                LastName = a.LastName,
                Role = a.Role,
                IsActive = a.IsActive,
                Is2FAEnabled = a.Is2FAEnabled,
                LastLoginAt = a.LastLoginAt
            })
            .ToListAsync(ct);

        return new PagedResponse<AdminListItemDto>
        {
            Data = admins,
            Pagination = new PaginationMeta
            {
                Page = query.PageNumber,
                PageSize = query.PageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<AdminDetailDto> CreateAdminAsync(CreateAdminRequestDto dto, CancellationToken ct = default)
    {
        var email = AdminAccountHelper.NormalizeEmail(dto.Email);
        if (await _adminRepo.Query().AnyAsync(admin => admin.Email == email, ct))
        {
            throw new InvalidOperationException("Email is already in use by another admin.");
        }

        var role = AdminAccountHelper.NormalizeAdminRole(dto.Role);
        AdminAccountHelper.ValidatePassword(dto.Password);
        var admin = new AdminAccount
        {
            Email = email,
            PasswordHash = PasswordHelper.HashPassword(dto.Password),
            FirstName = AdminAccountHelper.RequireValue(dto.FirstName, "First name"),
            LastName = AdminAccountHelper.RequireValue(dto.LastName, "Last name"),
            Role = role,
            IsActive = dto.IsActive,
            Permissions = AdminAccountHelper.ResolvePermissions(role, dto.Permissions),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _adminRepo.AddAsync(admin, ct);
        await _adminRepo.SaveChangesAsync(ct);
        return await GetAdminAsync(admin.AdminId, ct);
    }

    public async Task<AdminDetailDto> GetAdminAsync(Guid adminId, CancellationToken ct = default)
    {
        var a = await _adminRepo.GetByIdAsync(adminId, ct);
        if (a == null) throw new KeyNotFoundException($"Admin {adminId} not found.");
        return new AdminDetailDto
        {
            AdminId = a.AdminId,
            Email = a.Email,
            Role = a.Role,
            FirstName = a.FirstName,
            LastName = a.LastName,
            IsActive = a.IsActive,
            Is2FAEnabled = a.Is2FAEnabled,
            LastLoginAt = a.LastLoginAt,
            Permissions = a.Permissions,
            FailedLoginAttempts = a.FailedLoginAttempts,
            LockoutEnd = a.LockoutEnd
        };
    }

    public async Task UpdateAdminAsync(Guid adminId, UpdateAdminRequestDto dto, CancellationToken ct = default)
    {
        var a = await _adminRepo.GetByIdAsync(adminId, ct);
        if (a == null) throw new KeyNotFoundException($"Admin {adminId} not found.");

        var email = AdminAccountHelper.NormalizeEmail(dto.Email);
        if (!email.Equals(a.Email, StringComparison.OrdinalIgnoreCase) &&
            await _adminRepo.Query().AnyAsync(admin => admin.Email == email && admin.AdminId != adminId, ct))
        {
            throw new InvalidOperationException("Email is already in use by another admin.");
        }

        var role = AdminAccountHelper.NormalizeAdminRole(dto.Role);
        a.Email = email;
        a.FirstName = AdminAccountHelper.RequireValue(dto.FirstName, "First name");
        a.LastName = AdminAccountHelper.RequireValue(dto.LastName, "Last name");
        a.Role = role;
        a.IsActive = dto.IsActive;
        a.Permissions = AdminAccountHelper.ResolvePermissions(role, dto.Permissions);
        a.UpdatedAt = DateTime.UtcNow;

        _adminRepo.Update(a);

        if (!a.IsActive)
        {
            await RevokeActiveTokensAsync(adminId, ct);
        }

        await _adminRepo.SaveChangesAsync(ct);
    }

    public async Task DeleteAdminAsync(Guid adminId, CancellationToken ct = default)
    {
        var a = await _adminRepo.GetByIdAsync(adminId, ct);
        if (a != null)
        {
            await RevokeActiveTokensAsync(adminId, ct);
            _adminRepo.Remove(a);
            await _adminRepo.SaveChangesAsync(ct);
        }
    }

    public async Task ResetAdminPasswordAsync(Guid adminId, CancellationToken ct = default)
    {
        var admin = await _adminRepo.GetByIdAsync(adminId, ct)
            ?? throw new KeyNotFoundException($"Admin {adminId} not found.");

        await RevokeActiveTokensAsync(adminId, ct);
        await _adminRepo.SaveChangesAsync(ct);
        await _adminAuthService.ForgotPasswordAsync(admin.Email);
    }

    public async Task TerminateAdminSessionsAsync(Guid adminId, CancellationToken ct = default)
    {
        _ = await _adminRepo.GetByIdAsync(adminId, ct)
            ?? throw new KeyNotFoundException($"Admin {adminId} not found.");

        await RevokeActiveTokensAsync(adminId, ct);
        await _adminRepo.SaveChangesAsync(ct);
    }

    private async Task UpsertRuleAsync(string group, string key, string? value, string description, CancellationToken ct)
    {
        var rule = await _ruleRepo.Query()
            .FirstOrDefaultAsync(item => item.Group == group && item.Key == key, ct);

        if (rule == null)
        {
            rule = new PlatformRule
            {
                Group = group,
                Key = key,
                Value = value ?? string.Empty,
                Description = description,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _ruleRepo.AddAsync(rule, ct);
            return;
        }

        rule.Value = value ?? string.Empty;
        rule.Description = description;
        rule.IsActive = true;
        rule.UpdatedAt = DateTime.UtcNow;
        _ruleRepo.Update(rule);
    }

    private async Task RevokeActiveTokensAsync(Guid adminId, CancellationToken ct)
    {
        var tokens = await _db.RefreshTokens
            .Where(token => token.UserId == adminId && !token.IsUsed && !token.IsRevoked)
            .ToListAsync(ct);

        foreach (var token in tokens)
        {
            token.IsRevoked = true;
        }
    }

    private static string GetRuleValue(IReadOnlyDictionary<string, string> rules, string key, string defaultValue = "")
    {
        return rules.TryGetValue(key, out var value) ? value : defaultValue;
    }

    private static Dictionary<string, string> DeserializeExternalServices(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new Dictionary<string, string>();
        }

        return JsonSerializer.Deserialize<Dictionary<string, string>>(value) ?? new Dictionary<string, string>();
    }
}
