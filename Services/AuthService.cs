using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using NaviDeals.AdminAPI.Constants;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Auth;
using NaviDeals.AdminAPI.Helpers;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Models.Enums;
using NaviDeals.AdminAPI.Services.Interfaces;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace NaviDeals.AdminAPI.Services;

public class AuthService : IAuthService
{
    private const string OtpCacheKeyPrefix = "auth:otp:";
    private const string PasswordResetCacheKeyPrefix = "auth:password-reset:";
    private const int MaxFailedLoginAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly AppDbContext _db;
    private readonly IJwtService _jwtService;
    private readonly ILogger<AuthService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly IDistributedCache _cache;
    private readonly IEmailService _emailService;
    private readonly IAuditService _auditService;

    public AuthService(
        AppDbContext db,
        IJwtService jwtService,
        ILogger<AuthService> logger,
        IConfiguration configuration,
        IHostEnvironment environment,
        IDistributedCache cache,
        IEmailService emailService,
        IAuditService auditService)
    {
        _db = db;
        _jwtService = jwtService;
        _logger = logger;
        _configuration = configuration;
        _environment = environment;
        _cache = cache;
        _emailService = emailService;
        _auditService = auditService;
    }


    public async Task<TokenResponseDto> RefreshTokenAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new ArgumentException("Refresh token is required.");
        }

        var storedToken = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == HashToken(refreshToken));

        if (storedToken == null || !storedToken.IsActive)
        {
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");
        }

        var subject = await ResolveTokenSubjectAsync(storedToken.UserId, storedToken.Role);
        var newRefreshToken = _jwtService.GenerateRefreshToken();

        storedToken.IsUsed = true;
        storedToken.ReplacedByToken = HashToken(newRefreshToken);
        _db.RefreshTokens.Add(CreateRefreshTokenEntity(storedToken.UserId, subject.Role, newRefreshToken));

        var newAccessToken = _jwtService.GenerateAccessToken(
            storedToken.UserId,
            subject.Email,
            subject.Role,
            subject.Permissions);

        await _db.SaveChangesAsync();

        return new TokenResponseDto
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
            ExpiresIn = GetAccessTokenExpiryMinutes() * 60
        };
    }

    public async Task LogoutAsync(ClaimsPrincipal user)
    {
        var userId = GetUserIdFromClaims(user);
        await RevokeActiveTokensAsync(userId);
        await _db.SaveChangesAsync();
        await _auditService.LogAsync(userId, "LOGOUT", "Auth", userId.ToString(), null, "N/A");
        _logger.LogInformation("User {UserId} logged out and active refresh tokens were revoked", userId);
    }




    public async Task ForgotPasswordAsync(string email)
    {
        var normalizedEmail = AdminAccountHelper.NormalizeEmail(email);
        if (!await AccountExistsAsync(normalizedEmail))
        {
            return;
        }

        await SendOtpAsync(normalizedEmail);
        _logger.LogInformation("Password recovery initiated for an existing account");
    }

    public async Task ResetPasswordAsync(string token, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException("Password reset token is required.");
        }

        AdminAccountHelper.ValidatePassword(newPassword);

        var cacheKey = GetPasswordResetCacheKey(token);
        var normalizedEmail = await _cache.GetStringAsync(cacheKey);
        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            throw new UnauthorizedAccessException("Invalid or expired password reset token.");
        }

        var admin = await _db.AdminAccounts.FirstOrDefaultAsync(a => EF.Functions.ILike(a.Email, normalizedEmail));
        if (admin != null)
        {
            admin.PasswordHash = PasswordHelper.HashPassword(newPassword);
            admin.UpdatedAt = DateTime.UtcNow;
            await RevokeActiveTokensAsync(admin.AdminId);
            await _db.SaveChangesAsync();
            await _cache.RemoveAsync(cacheKey);

            await _auditService.LogAsync(admin.AdminId, "RESET_PASSWORD_ADMIN", "AdminAccount", admin.AdminId.ToString(), null, "N/A");
            _logger.LogInformation("Password reset completed for admin {AdminId}", admin.AdminId);
            return;
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email != null && EF.Functions.ILike(u.Email, normalizedEmail))
            ?? throw new KeyNotFoundException("Account not found.");

        user.PasswordHash = PasswordHelper.HashPassword(newPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await RevokeActiveTokensAsync(user.UserId);
        await _db.SaveChangesAsync();
        await _cache.RemoveAsync(cacheKey);

        _logger.LogInformation("Password reset completed for user {UserId}", user.UserId);
    }

    public async Task SendOtpAsync(string email)
    {
        var normalizedEmail = AdminAccountHelper.NormalizeEmail(email);
        if (!await AccountExistsAsync(normalizedEmail))
        {
            return;
        }

        var otp = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        await _cache.SetStringAsync(
            GetOtpCacheKey(normalizedEmail),
            otp,
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            });

        await _emailService.SendOtpEmailAsync(normalizedEmail, otp);
    }

    public async Task<string?> ValidateOtpAsync(string email, string otp)
    {
        var normalizedEmail = AdminAccountHelper.NormalizeEmail(email);
        var expectedOtp = await _cache.GetStringAsync(GetOtpCacheKey(normalizedEmail));
        var providedOtp = otp?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(expectedOtp) || expectedOtp.Length != providedOtp.Length)
        {
            return null;
        }

        var isValid = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expectedOtp),
            Encoding.UTF8.GetBytes(providedOtp));

        if (!isValid)
        {
            return null;
        }

        await _cache.RemoveAsync(GetOtpCacheKey(normalizedEmail));

        var resetToken = _jwtService.GenerateRefreshToken();
        await _cache.SetStringAsync(
            GetPasswordResetCacheKey(resetToken),
            normalizedEmail,
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)
            });

        return resetToken;
    }


    // BootstrapAdminAsync removed for security. Initial admins should be created via SQL or secure management tools.

    public async Task<UserLoginResponseDto> RegisterUserAsync(UserRegisterRequestDto dto, string? ipAddress = null)
    {
        var normalizedEmail = AdminAccountHelper.NormalizeEmail(dto.Email);
        AdminAccountHelper.ValidatePassword(dto.Password);

        if (await AccountExistsAsync(normalizedEmail))
        {
            throw new InvalidOperationException("Email is already taken.");
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            Email = normalizedEmail,
            FirstName = AdminAccountHelper.RequireValue(dto.FirstName, "First name"),
            LastName = AdminAccountHelper.RequireValue(dto.LastName, "Last name"),
            PasswordHash = PasswordHelper.HashPassword(dto.Password),
            Role = Roles.Customer,
            IsActive = true,
            Status = UserStatus.Active,
            StatusChangedAt = now,
            LastLoginAt = now,
            LastLoginIp = ipAddress,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.Users.Add(user);
        var permissions = ResolvePermissions(Roles.Customer, null);
        var accessToken = _jwtService.GenerateAccessToken(user.UserId, user.Email, Roles.Customer, permissions);
        var refreshToken = _jwtService.GenerateRefreshToken();
        _db.RefreshTokens.Add(CreateRefreshTokenEntity(user.UserId, Roles.Customer, refreshToken, ipAddress));

        await _db.SaveChangesAsync();

        _logger.LogInformation("Registered customer account {UserId}", user.UserId);

        return new UserLoginResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = GetAccessTokenExpiryMinutes() * 60,
            Role = Roles.Customer,
            UserId = user.UserId
        };
    }

    public async Task<UserLoginResponseDto> RegisterKeeperAsync(KeeperRegisterRequestDto dto, string? ipAddress = null)
    {
        var normalizedEmail = AdminAccountHelper.NormalizeEmail(dto.Email);
        AdminAccountHelper.ValidatePassword(dto.Password);

        if (await AccountExistsAsync(normalizedEmail))
        {
            throw new InvalidOperationException("Email is already taken.");
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            Email = normalizedEmail,
            FirstName = AdminAccountHelper.RequireValue(dto.FirstName, "First name"),
            LastName = AdminAccountHelper.RequireValue(dto.LastName, "Last name"),
            PasswordHash = PasswordHelper.HashPassword(dto.Password),
            Role = Roles.Keeper,
            IsActive = true,
            Status = UserStatus.Active,
            StatusChangedAt = now,
            LastLoginAt = now,
            LastLoginIp = ipAddress,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.Users.Add(user);

        var keeper = new Keeper
        {
            UserId = user.UserId,
            BusinessName = AdminAccountHelper.RequireValue(dto.BusinessName, "Business name"),
            BusinessLicense = dto.BusinessLicense?.Trim(),
            Status = NaviDeals.AdminAPI.Models.Enums.KeeperStatus.PendingApproval
        };
        _db.Keepers.Add(keeper);

        var permissions = ResolvePermissions(Roles.Keeper, null);
        var accessToken = _jwtService.GenerateAccessToken(user.UserId, user.Email, Roles.Keeper, permissions);
        var refreshToken = _jwtService.GenerateRefreshToken();
        _db.RefreshTokens.Add(CreateRefreshTokenEntity(user.UserId, Roles.Keeper, refreshToken, ipAddress));

        await _db.SaveChangesAsync();

        _logger.LogInformation("Registered keeper account {UserId}", user.UserId);

        return new UserLoginResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = GetAccessTokenExpiryMinutes() * 60,
            Role = Roles.Keeper,
            UserId = user.UserId
        };
    }

    public async Task<UserLoginResponseDto> UserLoginAsync(UserLoginRequestDto dto, string? ipAddress = null)
    {
        var normalizedEmail = AdminAccountHelper.NormalizeEmail(dto.Email);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email != null && EF.Functions.ILike(u.Email, normalizedEmail));

        if (user == null)
        {
            _logger.LogWarning("Failed login attempt for non-existent user: {Email}", normalizedEmail);
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.UtcNow)
        {
            _logger.LogWarning("Login attempt for locked out user: {Email}", normalizedEmail);
            throw new UnauthorizedAccessException("Account is temporarily locked. Please try again later.");
        }

        if (string.IsNullOrWhiteSpace(user.PasswordHash) || !PasswordHelper.VerifyPassword(dto.Password, user.PasswordHash))
        {
            _logger.LogWarning("Invalid password for user: {Email}", normalizedEmail);
            await RegisterFailedUserLoginAsync(user);
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        NormalizeExpiredSuspension(user);
        EnsureUserCanAuthenticate(user, normalizedEmail);

        // Reset failed attempts on success
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastLoginAt = DateTime.UtcNow;
        user.LastLoginIp = ipAddress;
        user.UpdatedAt = DateTime.UtcNow;

        var permissions = ResolvePermissions(user.Role, null);
        var accessToken = _jwtService.GenerateAccessToken(user.UserId, user.Email ?? normalizedEmail, user.Role, permissions);
        var refreshToken = _jwtService.GenerateRefreshToken();
        _db.RefreshTokens.Add(CreateRefreshTokenEntity(user.UserId, user.Role, refreshToken, ipAddress));

        await _db.SaveChangesAsync();

        _logger.LogInformation("User {UserId} logged in successfully from {IP}", user.UserId, ipAddress ?? "unknown");

        return new UserLoginResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = GetAccessTokenExpiryMinutes() * 60,
            Role = user.Role,
            UserId = user.UserId
        };
    }

    private Guid GetUserIdFromClaims(ClaimsPrincipal user)
    {
        var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(idClaim) || !Guid.TryParse(idClaim, out var adminId))
        {
            throw new UnauthorizedAccessException("Invalid token.");
        }

        return adminId;
    }

    private RefreshToken CreateRefreshTokenEntity(Guid userId, string role, string rawToken, string? createdByIp = null)
    {
        return new RefreshToken
        {
            Token = HashToken(rawToken),
            UserId = userId,
            Role = role,
            CreatedByIp = createdByIp,
            ExpiresAt = DateTime.UtcNow.AddDays(GetRefreshTokenExpiryDays())
        };
    }

    private async Task<(string Email, string Role, List<string> Permissions)> ResolveTokenSubjectAsync(Guid userId, string role)
    {
        var admin = await _db.AdminAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.AdminId == userId);
        if (admin != null)
        {
            if (!admin.IsActive)
            {
                throw new UnauthorizedAccessException("Token subject is inactive.");
            }

            return (admin.Email, admin.Role, ResolvePermissions(admin.Role, admin.Permissions));
        }

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId)
            ?? throw new UnauthorizedAccessException("Token subject could not be resolved.");

        if (!IsUserActive(user))
        {
            throw new UnauthorizedAccessException("Token subject is inactive.");
        }

        return (user.Email ?? userId.ToString(), user.Role, ResolvePermissions(user.Role, null));
    }

    private async Task<bool> AccountExistsAsync(string normalizedEmail)
    {
        return await _db.AdminAccounts.AnyAsync(a => EF.Functions.ILike(a.Email, normalizedEmail)) ||
               await _db.Users.AnyAsync(u => u.Email != null && EF.Functions.ILike(u.Email, normalizedEmail));
    }


    private async Task RegisterFailedUserLoginAsync(User user)
    {
        user.FailedLoginAttempts += 1;
        user.UpdatedAt = DateTime.UtcNow;

        if (user.FailedLoginAttempts >= MaxFailedLoginAttempts)
        {
            user.LockoutEnd = DateTime.UtcNow.Add(LockoutDuration);
            user.FailedLoginAttempts = 0;
        }

        await _db.SaveChangesAsync();
    }

    private async Task RevokeActiveTokensAsync(Guid userId)
    {
        var tokens = await _db.RefreshTokens
            .Where(t => t.UserId == userId && !t.IsUsed && !t.IsRevoked)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.IsRevoked = true;
        }
    }

    private static bool IsUserActive(User user)
    {
        return user.IsActive && user.Status == UserStatus.Active;
    }

    private static void NormalizeExpiredSuspension(User user)
    {
        if (user.Status == UserStatus.Suspended &&
            user.SuspendedUntil.HasValue &&
            user.SuspendedUntil.Value <= DateTime.UtcNow)
        {
            user.Status = UserStatus.Active;
            user.IsActive = true;
            user.StatusReason = null;
            user.SuspendedUntil = null;
            user.StatusChangedAt = DateTime.UtcNow;
        }
    }

    private void EnsureUserCanAuthenticate(User user, string normalizedEmail)
    {
        if (IsUserActive(user))
        {
            return;
        }

        _logger.LogWarning("Login attempt for inactive user: {Email}", normalizedEmail);

        throw user.Status switch
        {
            UserStatus.Banned => new UnauthorizedAccessException("Account is banned."),
            UserStatus.Suspended when user.SuspendedUntil.HasValue =>
                new UnauthorizedAccessException($"Account is suspended until {user.SuspendedUntil.Value:yyyy-MM-dd HH:mm:ss} UTC."),
            UserStatus.Suspended => new UnauthorizedAccessException("Account is suspended."),
            UserStatus.PendingVerification => new UnauthorizedAccessException("Account is pending verification."),
            _ => new UnauthorizedAccessException("Account is inactive.")
        };
    }

    private static List<string> ResolvePermissions(string role, IEnumerable<string>? permissions)
    {
        return permissions?.Any() == true
            ? permissions.Distinct(StringComparer.OrdinalIgnoreCase).ToList()
            : AppPermissions.RoleDefaults.GetValueOrDefault(role, new List<string>()).ToList();
    }

    private int GetAccessTokenExpiryMinutes()
    {
        return int.TryParse(_configuration["JwtSettings:AccessTokenExpiryMinutes"], out var minutes) && minutes > 0
            ? minutes
            : 30;
    }

    private int GetRefreshTokenExpiryDays()
    {
        return int.TryParse(_configuration["JwtSettings:RefreshTokenExpiryDays"], out var days) && days > 0
            ? days
            : 7;
    }

    private static string HashToken(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    private static string GetOtpCacheKey(string normalizedEmail) => $"{OtpCacheKeyPrefix}{normalizedEmail}";

    private static string GetPasswordResetCacheKey(string token) => $"{PasswordResetCacheKeyPrefix}{token}";
}
