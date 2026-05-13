using System.Security.Claims;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Auth;
using NaviDeals.AdminAPI.DTOs.Users;

namespace NaviDeals.AdminAPI.Services.Interfaces;

public interface IAuthService
{
    // Common
    Task<TokenResponseDto> RefreshTokenAsync(string refreshToken);
    Task LogoutAsync(ClaimsPrincipal user);
    Task ForgotPasswordAsync(string email);
    Task ResetPasswordAsync(string token, string newPassword);
    Task SendOtpAsync(string email);
    Task<string?> ValidateOtpAsync(string email, string otp);

    // User/Keeper specific
    Task<UserLoginResponseDto> RegisterUserAsync(UserRegisterRequestDto dto, string? ipAddress = null);
    Task<UserLoginResponseDto> RegisterKeeperAsync(KeeperRegisterRequestDto dto, string? ipAddress = null);
    Task<UserLoginResponseDto> UserLoginAsync(UserLoginRequestDto dto, string? ipAddress = null);
}
