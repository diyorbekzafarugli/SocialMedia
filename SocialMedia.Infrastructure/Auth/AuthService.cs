using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SocialMedia.Application.Common;
using SocialMedia.Application.Dtos;
using SocialMedia.Application.Interfaces;
using SocialMedia.Domain.Entities;
using SocialMedia.Domain.Enums;
using SocialMedia.Infrastructure.Persistence;

namespace SocialMedia.Infrastructure.Auth;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly JwtOptions _opt;

    public AuthService(AppDbContext db, IPasswordHasher hasher, ITokenService tokens, IOptions<JwtOptions> opt)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
        _opt = opt.Value;
    }

    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest dto)
    {
        dto = dto with
        {
            UserName = dto.UserName.Trim(),
            Email = dto.Email.Trim().ToLowerInvariant()
        };

        if (dto.Password.Length < 6) return Result<AuthResponse>.Fail("Parol kamida 6 ta belgidan iborat bo'lsin");

        var exists = await _db.Users.AnyAsync(u => u.Email == dto.Email || u.UserName == dto.UserName);
        if (exists) return Result<AuthResponse>.Fail("Email yoki username band");

        var user = new User
        {
            Id = Guid.NewGuid(),
            UserName = dto.UserName,
            Email = dto.Email,
            PasswordHash = _hasher.Hash(dto.Password),
            Role = UserRole.User,
            CreatedAtUtc = DateTime.UtcNow
        };

        var refreshPlain = _tokens.CreateRefreshToken();
        var refreshHash = _tokens.HashToken(refreshPlain);

        var refresh = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = refreshHash,
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(_opt.RefreshTokenDays)
        };

        _db.Users.Add(user);
        _db.RefreshTokens.Add(refresh);
        await _db.SaveChangesAsync();

        var access = _tokens.CreateAccessToken(user.Id, user.UserName, user.Role.ToString());
        return Result<AuthResponse>.Ok(new AuthResponse(access, refreshPlain));
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        var user = await _db.Users.Include(u => u.RefreshTokens)
            .SingleOrDefaultAsync(u => u.Email == email);

        if (user is null) return Result<AuthResponse>.Fail("Email yoki parol xato");
        if (!user.IsActive) return Result<AuthResponse>.Fail("Akkount aktiv emas");

        if (!_hasher.Verify(dto.Password, user.PasswordHash))
            return Result<AuthResponse>.Fail("Email yoki parol xato");

        // eski tokenlarni o'chirmaymiz, lekin xohlasa bitta aktiv qilsak bo'ladi
        var refreshPlain = _tokens.CreateRefreshToken();
        var refreshHash = _tokens.HashToken(refreshPlain);

        _db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = refreshHash,
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(_opt.RefreshTokenDays)
        });

        await _db.SaveChangesAsync();

        var access = _tokens.CreateAccessToken(user.Id, user.UserName, user.Role.ToString());
        return Result<AuthResponse>.Ok(new AuthResponse(access, refreshPlain));
    }

    public async Task<Result<AuthResponse>> RefreshAsync(RefreshRequest dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RefreshToken))
            return Result<AuthResponse>.Fail("Refresh token yo'q");

        var incomingHash = _tokens.HashToken(dto.RefreshToken);

        var token = await _db.RefreshTokens
            .Include(t => t.User)
            .SingleOrDefaultAsync(t => t.TokenHash == incomingHash);

        if (token is null) return Result<AuthResponse>.Fail("Refresh token noto'g'ri");
        if (token.IsRevoked) return Result<AuthResponse>.Fail("Refresh token bekor qilingan");
        if (token.IsExpired) return Result<AuthResponse>.Fail("Refresh token muddati tugagan");
        if (token.User is null || !token.User.IsActive) return Result<AuthResponse>.Fail("User topilmadi yoki aktiv emas");

        // rotation
        var newRefreshPlain = _tokens.CreateRefreshToken();
        var newRefreshHash = _tokens.HashToken(newRefreshPlain);

        token.RevokedAtUtc = DateTime.UtcNow;
        token.ReplacedByTokenHash = newRefreshHash;

        _db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = token.UserId,
            TokenHash = newRefreshHash,
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(_opt.RefreshTokenDays)
        });

        await _db.SaveChangesAsync();

        var access = _tokens.CreateAccessToken(token.User.Id, token.User.UserName, token.User.Role.ToString());
        return Result<AuthResponse>.Ok(new AuthResponse(access, newRefreshPlain));
    }

    public async Task<Result<bool>> LogoutAsync(RefreshRequest dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RefreshToken))
            return Result<bool>.Fail("Refresh token yo'q");

        var incomingHash = _tokens.HashToken(dto.RefreshToken);

        var token = await _db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == incomingHash);
        if (token is null) return Result<bool>.Ok(true);

        token.RevokedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Result<bool>.Ok(true);
    }

    private RefreshToken CreateRefreshTokenEntity(Guid userId)
    {
        var refreshPlain = _tokens.CreateRefreshToken();
        var refreshHash = _tokens.HashToken(refreshPlain);

        // Register'da refresh tokenni response qaytarish uchun plain kerak bo'ladi.
        // Register response'ni to'g'rilash uchun quyidagi patternni ishlatamiz:
        // Register metodida tokenni qaytarish: refreshPlain'ni tashqarida ushlab turamiz.
        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = refreshHash,
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(_opt.RefreshTokenDays)
        };
    }
}