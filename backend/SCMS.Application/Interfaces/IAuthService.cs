using SCMS.Application.DTOs.Auth;

namespace SCMS.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> RegisterBusinessAsync(RegisterBusinessRequest request);
    Task<AuthResponse> RefreshAsync(string refreshToken);
    Task LogoutAsync(Guid userId, string refreshToken);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request);
    Task ForgotPasswordAsync(ForgotPasswordRequest request);
    Task ResetPasswordAsync(ResetPasswordRequest request);
    Task<UserInfo> GetMeAsync(Guid userId);
}
