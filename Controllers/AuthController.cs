using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Auth;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) => _authService = authService;

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
        => Ok(ApiResponse<LoginResponseDto>.Ok(await _authService.LoginAsync(dto)));

    [HttpPost("bootstrap-admin")]
    [AllowAnonymous]
    public async Task<IActionResult> BootstrapAdmin([FromBody] CreateAdminRequestDto dto)
        => Created("", ApiResponse<object>.Ok(await _authService.BootstrapAdminAsync(dto)));

    [HttpPost("register-user")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterUser([FromBody] UserRegisterRequestDto dto)
        => Ok(ApiResponse<UserLoginResponseDto>.Ok(await _authService.RegisterUserAsync(dto)));

    [HttpPost("register-keeper")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterKeeper([FromBody] KeeperRegisterRequestDto dto)
        => Ok(ApiResponse<UserLoginResponseDto>.Ok(await _authService.RegisterKeeperAsync(dto)));

    [HttpPost("user-login")]
    [AllowAnonymous]
    public async Task<IActionResult> UserLogin([FromBody] UserLoginRequestDto dto)
        => Ok(ApiResponse<UserLoginResponseDto>.Ok(await _authService.UserLoginAsync(dto)));

    [HttpPost("refresh-token")]
    [AllowAnonymous]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto dto)
        => Ok(ApiResponse<TokenResponseDto>.Ok(await _authService.RefreshTokenAsync(dto.RefreshToken)));

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _authService.LogoutAsync(User);
        return NoContent();
    }

    [HttpPost("send-otp")]
    [AllowAnonymous]
    public async Task<IActionResult> SendOtp([FromBody] ForgotPasswordRequestDto dto)
    {
        await _authService.SendOtpAsync(dto.Email);
        return Ok(ApiResponse<object?>.Ok(null, "OTP sent successfully"));
    }

    [HttpPost("validate-otp")]
    [AllowAnonymous]
    public async Task<IActionResult> ValidateOtp([FromBody] VerifyOtpRequestDto dto)
    {
        var resetToken = await _authService.ValidateOtpAsync(dto.Email, dto.Otp);
        return resetToken is not null
            ? Ok(ApiResponse<OtpValidationResponseDto>.Ok(new OtpValidationResponseDto { ResetToken = resetToken }, "OTP validated"))
            : BadRequest(ApiResponse<object>.Fail("AUTH001", "Invalid or expired OTP"));
    }

    [HttpPost("google")]
    [AllowAnonymous]
    public async Task<IActionResult> GoogleLogin([FromBody] ExternalLoginRequestDto dto)
        => Ok(ApiResponse<LoginResponseDto>.Ok(await _authService.ExternalLoginAsync("Google", dto.Token)));

    [HttpPost("apple")]
    [AllowAnonymous]
    public async Task<IActionResult> AppleLogin([FromBody] ExternalLoginRequestDto dto)
        => Ok(ApiResponse<LoginResponseDto>.Ok(await _authService.ExternalLoginAsync("Apple", dto.Token)));

    [HttpPost("facebook")]
    [AllowAnonymous]
    public async Task<IActionResult> FacebookLogin([FromBody] ExternalLoginRequestDto dto)
        => Ok(ApiResponse<LoginResponseDto>.Ok(await _authService.ExternalLoginAsync("Facebook", dto.Token)));

    [HttpPost("firebase")]
    [AllowAnonymous]
    public async Task<IActionResult> FirebaseLogin([FromBody] ExternalLoginRequestDto dto)
        => Ok(ApiResponse<LoginResponseDto>.Ok(await _authService.ExternalLoginAsync("Firebase", dto.Token, dto.FullName)));

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto dto)
    {
        await _authService.ForgotPasswordAsync(dto.Email);
        return Ok(ApiResponse<object?>.Ok(null, "Recovery instructions sent if the account exists"));
    }

    [HttpPost("verify-otp")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequestDto dto)
    {
        var resetToken = await _authService.ValidateOtpAsync(dto.Email, dto.Otp);
        return resetToken is not null
            ? Ok(ApiResponse<OtpValidationResponseDto>.Ok(new OtpValidationResponseDto { ResetToken = resetToken }, "OTP verified"))
            : BadRequest(ApiResponse<object>.Fail("AUTH001", "Invalid or expired OTP"));
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto dto)
    {
        await _authService.ResetPasswordAsync(dto.Token, dto.NewPassword);
        return Ok(ApiResponse<object?>.Ok(null, "Password reset successfully"));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto dto)
    {
        await _authService.ChangePasswordAsync(User, dto);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetMe()
        => Ok(ApiResponse<AdminProfileDto>.Ok(await _authService.GetCurrentUserAsync(User)));
}
