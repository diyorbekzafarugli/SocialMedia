using Microsoft.AspNetCore.Mvc;
using SocialMedia.Application.Dtos;
using SocialMedia.Application.Interfaces;

namespace SocialMedia.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest dto)
    {
        var res = await _auth.RegisterAsync(dto);
        return res.Success ? Ok(res.Data) : BadRequest(res.Error);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest dto)
    {
        var res = await _auth.LoginAsync(dto);
        return res.Success ? Ok(res.Data) : BadRequest(res.Error);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest dto)
    {
        var res = await _auth.RefreshAsync(dto);
        return res.Success ? Ok(res.Data) : BadRequest(res.Error);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshRequest dto)
    {
        var res = await _auth.LogoutAsync(dto);
        return res.Success ? Ok(true) : BadRequest(res.Error);
    }
}