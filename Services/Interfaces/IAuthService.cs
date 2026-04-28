using System.Security.Claims;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Auth;
using NaviDeals.AdminAPI.DTOs.Users;

namespace NaviDeals.AdminAPI.Services.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto dto);
    Task<TokenResponseDto> RefreshTokenAsync(string refreshToken);
    Task LogoutAsync(ClaimsPrincipal user);
    Task ChangePasswordAsync(ClaimsPrincipal user, ChangePasswordRequestDto dto);
    Task<AdminProfileDto> GetCurrentUserAsync(ClaimsPrincipal user);
    Task<object> Setup2FAAsync(ClaimsPrincipal user);
    Task Enable2FAAsync(ClaimsPrincipal user, string totp);
    Task Disable2FAAsync(ClaimsPrincipal user, string totp);
    Task ForgotPasswordAsync(string email);
    Task ResetPasswordAsync(string token, string newPassword);
    Task SendOtpAsync(string email);
    Task<string?> ValidateOtpAsync(string email, string otp);
    Task<LoginResponseDto> ExternalLoginAsync(string provider, string token, string? fullName = null);
    Task<object> BootstrapAdminAsync(CreateAdminRequestDto dto);
    Task<UserLoginResponseDto> RegisterUserAsync(UserRegisterRequestDto dto);
    Task<UserLoginResponseDto> RegisterKeeperAsync(KeeperRegisterRequestDto dto);
    Task<UserLoginResponseDto> UserLoginAsync(UserLoginRequestDto dto);
    Task UpdateProfileAsync(ClaimsPrincipal user, UpdateAdminProfileDto dto);
}
