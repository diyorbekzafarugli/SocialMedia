using SocialMedia.Application.Common;
using SocialMedia.Application.Dtos;

namespace SocialMedia.Application.Interfaces;

public interface IAuthService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest dto);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest dto);
    Task<Result<AuthResponse>> RefreshAsync(RefreshRequest dto);
    Task<Result<bool>> LogoutAsync(RefreshRequest dto);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface ITokenService
{
    string CreateAccessToken(Guid userId, string userName, string role);
    string CreateRefreshToken();
    string HashToken(string token);
}