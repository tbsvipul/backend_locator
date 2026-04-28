using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using NaviDeals.AdminAPI.Constants;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Auth;
using NaviDeals.AdminAPI.Helpers;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Services.Interfaces;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace NaviDeals.AdminAPI.Services;

public class AuthService : IAuthService
{
    private const string OtpCacheKeyPrefix = "auth:otp:";
    private const string PasswordResetCacheKeyPrefix = "auth:password-reset:";

    private readonly AppDbContext _db;
    private readonly IJwtService _jwtService;
    private readonly ILogger<AuthService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly IDistributedCache _cache;
    private readonly IEmailService _emailService;

    public AuthService(
        AppDbContext db,
        IJwtService jwtService,
        ILogger<AuthService> logger,
        IConfiguration configuration,
        IHostEnvironment environment,
        IDistributedCache cache,
        IEmailService emailService)
    {
        _db = db;
        _jwtService = jwtService;
        _logger = logger;
        _configuration = configuration;
        _environment = environment;
        _cache = cache;
        _emailService = emailService;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto)
    {
        var normalizedEmail = AdminAccountHelper.NormalizeEmail(dto.Email);
        var admin = await _db.AdminAccounts.FirstOrDefaultAsync(a => a.Email == normalizedEmail);

        if (admin == null || !PasswordHelper.VerifyPassword(dto.Password, admin.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        if (!admin.IsActive)
        {
            throw new UnauthorizedAccessException("Account is deactivated.");
        }

        if (admin.Is2FAEnabled)
        {
            if (string.IsNullOrWhiteSpace(dto.Totp))
            {
                throw new ArgumentException("2FA code is required.");
            }

            if (string.IsNullOrEmpty(admin.TotpSecret) || !TotpHelper.ValidateTotp(admin.TotpSecret, dto.Totp))
            {
                throw new UnauthorizedAccessException("Invalid 2FA code.");
            }
        }

        var permissions = ResolvePermissions(admin.Role, admin.Permissions);
        var accessToken = _jwtService.GenerateAccessToken(admin.AdminId, admin.Email, admin.Role, permissions);
        var refreshToken = _jwtService.GenerateRefreshToken();

        _db.RefreshTokens.Add(CreateRefreshTokenEntity(admin.AdminId, admin.Role, refreshToken));

        admin.LastLoginAt = DateTime.UtcNow;
        admin.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Admin {AdminId} logged in successfully", admin.AdminId);

        return new LoginResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = GetAccessTokenExpiryMinutes() * 60,
            Admin = new AdminProfileDto
            {
                AdminId = admin.AdminId,
                Email = admin.Email,
                FirstName = admin.FirstName,
                LastName = admin.LastName,
                Role = admin.Role,
                Permissions = permissions,
                Is2FAEnabled = admin.Is2FAEnabled,
                LastLoginAt = admin.LastLoginAt
            }
        };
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
            RefreshToken = newRefreshToken
        };
    }

    public async Task LogoutAsync(ClaimsPrincipal user)
    {
        var userId = GetUserIdFromClaims(user);
        var tokens = await _db.RefreshTokens
            .Where(t => t.UserId == userId && !t.IsUsed && !t.IsRevoked)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.IsRevoked = true;
        }

        await _db.SaveChangesAsync();
        _logger.LogInformation("User {UserId} logged out and active refresh tokens were revoked", userId);
    }

    public async Task ChangePasswordAsync(ClaimsPrincipal user, ChangePasswordRequestDto dto)
    {
        var adminId = GetUserIdFromClaims(user);
        var admin = await _db.AdminAccounts.FindAsync(adminId)
            ?? throw new KeyNotFoundException("Admin not found.");

        if (!PasswordHelper.VerifyPassword(dto.CurrentPassword, admin.PasswordHash))
        {
            throw new ArgumentException("Current password is incorrect.");
        }

        if (PasswordHelper.VerifyPassword(dto.NewPassword, admin.PasswordHash))
        {
            throw new ArgumentException("New password must be different from the current password.");
        }

        AdminAccountHelper.ValidatePassword(dto.NewPassword);

        admin.PasswordHash = PasswordHelper.HashPassword(dto.NewPassword);
        admin.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Admin {AdminId} changed password", adminId);
    }

    public async Task<AdminProfileDto> GetCurrentUserAsync(ClaimsPrincipal user)
    {
        var adminId = GetUserIdFromClaims(user);
        var admin = await _db.AdminAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.AdminId == adminId)
            ?? throw new KeyNotFoundException("Admin not found.");

        return new AdminProfileDto
        {
            AdminId = admin.AdminId,
            Email = admin.Email,
            FirstName = admin.FirstName,
            LastName = admin.LastName,
            Role = admin.Role,
            Permissions = ResolvePermissions(admin.Role, admin.Permissions),
            Is2FAEnabled = admin.Is2FAEnabled,
            LastLoginAt = admin.LastLoginAt
        };
    }

    public async Task UpdateProfileAsync(ClaimsPrincipal user, UpdateAdminProfileDto dto)
    {
        var adminId = GetUserIdFromClaims(user);
        var admin = await _db.AdminAccounts.FindAsync(adminId)
            ?? throw new KeyNotFoundException("Admin not found.");

        admin.FirstName = dto.FirstName ?? admin.FirstName;
        admin.LastName = dto.LastName ?? admin.LastName;
        
        if (!string.IsNullOrWhiteSpace(dto.Email))
        {
            var normalizedEmail = AdminAccountHelper.NormalizeEmail(dto.Email);
            if (admin.Email != normalizedEmail)
            {
                if (await _db.AdminAccounts.AnyAsync(a => a.Email == normalizedEmail))
                    throw new InvalidOperationException("Email is already taken.");
                admin.Email = normalizedEmail;
            }
        }

        admin.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Admin {AdminId} updated profile", adminId);
    }

    public async Task<object> Setup2FAAsync(ClaimsPrincipal user)
    {
        var adminId = GetUserIdFromClaims(user);
        var admin = await _db.AdminAccounts.FindAsync(adminId)
            ?? throw new KeyNotFoundException("Admin not found.");

        var secret = TotpHelper.GenerateSecret();
        admin.TotpSecret = secret;
        admin.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var qrUri = TotpHelper.GenerateQrUri(secret, admin.Email);
        return new { secret, qrUri };
    }

    public async Task Enable2FAAsync(ClaimsPrincipal user, string totp)
    {
        var adminId = GetUserIdFromClaims(user);
        var admin = await _db.AdminAccounts.FindAsync(adminId)
            ?? throw new KeyNotFoundException("Admin not found.");

        if (string.IsNullOrEmpty(admin.TotpSecret))
        {
            throw new InvalidOperationException("Please setup 2FA first.");
        }

        if (!TotpHelper.ValidateTotp(admin.TotpSecret, totp))
        {
            throw new ArgumentException("Invalid TOTP code.");
        }

        admin.Is2FAEnabled = true;
        admin.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Admin {AdminId} enabled 2FA", adminId);
    }

    public async Task Disable2FAAsync(ClaimsPrincipal user, string totp)
    {
        var adminId = GetUserIdFromClaims(user);
        var admin = await _db.AdminAccounts.FindAsync(adminId)
            ?? throw new KeyNotFoundException("Admin not found.");

        if (!admin.Is2FAEnabled)
        {
            throw new InvalidOperationException("2FA is not enabled.");
        }

        if (string.IsNullOrEmpty(admin.TotpSecret) || !TotpHelper.ValidateTotp(admin.TotpSecret, totp))
        {
            throw new ArgumentException("Invalid TOTP code.");
        }

        admin.Is2FAEnabled = false;
        admin.TotpSecret = null;
        admin.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Admin {AdminId} disabled 2FA", adminId);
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

        var admin = await _db.AdminAccounts.FirstOrDefaultAsync(a => a.Email == normalizedEmail);
        if (admin != null)
        {
            admin.PasswordHash = PasswordHelper.HashPassword(newPassword);
            admin.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            await _cache.RemoveAsync(cacheKey);

            _logger.LogInformation("Password reset completed for admin {AdminId}", admin.AdminId);
            return;
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail)
            ?? throw new KeyNotFoundException("Account not found.");

        user.PasswordHash = PasswordHelper.HashPassword(newPassword);
        user.UpdatedAt = DateTime.UtcNow;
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

    public Task<LoginResponseDto> ExternalLoginAsync(string provider, string token, string? fullName = null)
    {
        _logger.LogWarning("External login requested for provider {Provider}, but social login is disabled.", provider);
        throw new InvalidOperationException("Social login is disabled. Please use email and password.");
    }

    public async Task<object> BootstrapAdminAsync(CreateAdminRequestDto dto)
    {
        var bootstrapEnabled = _environment.IsDevelopment() ||
            _configuration.GetValue<bool>("Security:AllowAdminBootstrap");

        if (!bootstrapEnabled)
        {
            throw new InvalidOperationException("Admin bootstrap is disabled in this environment.");
        }

        if (await _db.AdminAccounts.AnyAsync())
        {
            throw new InvalidOperationException("Admin bootstrap has already been completed.");
        }

        var email = AdminAccountHelper.NormalizeEmail(dto.Email);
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

        _db.AdminAccounts.Add(admin);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Initial admin account created for admin {AdminId}", admin.AdminId);

        return new
        {
            adminId = admin.AdminId,
            email = admin.Email,
            role = admin.Role
        };
    }

    public async Task<UserLoginResponseDto> RegisterUserAsync(UserRegisterRequestDto dto)
    {
        var normalizedEmail = AdminAccountHelper.NormalizeEmail(dto.Email);
        AdminAccountHelper.ValidatePassword(dto.Password);

        if (await _db.Users.AnyAsync(u => u.Email == normalizedEmail))
        {
            throw new InvalidOperationException("Email is already taken.");
        }

        var user = new User
        {
            Email = normalizedEmail,
            FirstName = AdminAccountHelper.RequireValue(dto.FirstName, "First name"),
            LastName = AdminAccountHelper.RequireValue(dto.LastName, "Last name"),
            PasswordHash = PasswordHelper.HashPassword(dto.Password),
            Role = Roles.Customer,
            IsActive = true
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var permissions = ResolvePermissions(Roles.Customer, null);
        var token = _jwtService.GenerateAccessToken(user.UserId, user.Email, Roles.Customer, permissions);

        _logger.LogInformation("Registered customer account {UserId}", user.UserId);

        return new UserLoginResponseDto
        {
            AccessToken = token,
            Role = Roles.Customer,
            UserId = user.UserId
        };
    }

    public async Task<UserLoginResponseDto> RegisterKeeperAsync(KeeperRegisterRequestDto dto)
    {
        var normalizedEmail = AdminAccountHelper.NormalizeEmail(dto.Email);
        AdminAccountHelper.ValidatePassword(dto.Password);

        if (await _db.Users.AnyAsync(u => u.Email == normalizedEmail))
        {
            throw new InvalidOperationException("Email is already taken.");
        }

        var user = new User
        {
            Email = normalizedEmail,
            FirstName = AdminAccountHelper.RequireValue(dto.FirstName, "First name"),
            LastName = AdminAccountHelper.RequireValue(dto.LastName, "Last name"),
            PasswordHash = PasswordHelper.HashPassword(dto.Password),
            Role = Roles.Keeper,
            IsActive = true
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

        await _db.SaveChangesAsync();

        var permissions = ResolvePermissions(Roles.Keeper, null);
        var token = _jwtService.GenerateAccessToken(user.UserId, user.Email, Roles.Keeper, permissions);

        _logger.LogInformation("Registered keeper account {UserId}", user.UserId);

        return new UserLoginResponseDto
        {
            AccessToken = token,
            Role = Roles.Keeper,
            UserId = user.UserId
        };
    }

    public async Task<UserLoginResponseDto> UserLoginAsync(UserLoginRequestDto dto)
    {
        var normalizedEmail = AdminAccountHelper.NormalizeEmail(dto.Email);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        if (user == null || string.IsNullOrWhiteSpace(user.PasswordHash) || !PasswordHelper.VerifyPassword(dto.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("Account is suspended.");
        }

        user.LastLoginAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var permissions = ResolvePermissions(user.Role, null);
        var token = _jwtService.GenerateAccessToken(user.UserId, user.Email ?? normalizedEmail, user.Role, permissions);

        _logger.LogInformation("User {UserId} logged in successfully", user.UserId);

        return new UserLoginResponseDto
        {
            AccessToken = token,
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

    private RefreshToken CreateRefreshTokenEntity(Guid userId, string role, string rawToken)
    {
        return new RefreshToken
        {
            Token = HashToken(rawToken),
            UserId = userId,
            Role = role,
            ExpiresAt = DateTime.UtcNow.AddDays(GetRefreshTokenExpiryDays())
        };
    }

    private async Task<(string Email, string Role, List<string> Permissions)> ResolveTokenSubjectAsync(Guid userId, string role)
    {
        var admin = await _db.AdminAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.AdminId == userId);
        if (admin != null)
        {
            return (admin.Email, admin.Role, ResolvePermissions(admin.Role, admin.Permissions));
        }

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId)
            ?? throw new UnauthorizedAccessException("Token subject could not be resolved.");

        return (user.Email ?? userId.ToString(), user.Role, ResolvePermissions(user.Role, null));
    }

    private async Task<bool> AccountExistsAsync(string normalizedEmail)
    {
        return await _db.AdminAccounts.AnyAsync(a => a.Email == normalizedEmail) ||
               await _db.Users.AnyAsync(u => u.Email == normalizedEmail);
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
