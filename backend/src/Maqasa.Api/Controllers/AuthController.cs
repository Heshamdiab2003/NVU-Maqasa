using System.Security.Claims;
using Maqasa.Domain.Entities;
using Maqasa.Domain.Repositories;
using Maqasa.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Maqasa.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(
    IUserRepository userRepo,
    IUnitOfWork unitOfWork,
    AuthService authService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        var user = await userRepo.GetByUsernameAsync(req.Username.Trim(), ct);
        if (user is null || !authService.VerifyPassword(req.Password, user.PasswordHash))
            return Unauthorized(new { message = "اسم المستخدم أو كلمة المرور غير صحيحة." });

        if (!user.IsActive)
            return Unauthorized(new { message = "هذا الحساب موقوف حالياً. تواصل مع أدمن المقاصة." });

        var token = authService.CreateToken(user);
        return Ok(new AuthResponse(token, ToDto(user)));
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new { message = "يرجى إدخال الاسم الكامل واسم المستخدم وكلمة المرور." });

        var existing = await userRepo.GetByUsernameAsync(req.Username.Trim(), ct);
        if (existing is not null)
            return Conflict(new { message = "اسم المستخدم مسجل بالفعل." });

        var user = new AppUser
        {
            FullName = req.FullName.Trim(),
            Username = req.Username.Trim(),
            PasswordHash = authService.HashPassword(req.Password),
            Role = "Student",
            IsActive = true
        };

        await userRepo.AddAsync(user, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var token = authService.CreateToken(user);
        return Ok(new AuthResponse(token, ToDto(user)));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me(CancellationToken ct)
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idStr, out var userId)) return Unauthorized();
        var user = await userRepo.GetByIdAsync(userId, ct);
        return user is null ? Unauthorized() : Ok(ToDto(user));
    }

    private static UserDto ToDto(AppUser u) =>
        new(u.Id, u.FullName, u.Username, u.Role, u.IsActive, u.CreatedAtUtc);
}

public sealed record LoginRequest(string Username, string Password);
public sealed record RegisterRequest(string FullName, string Username, string Password);
public sealed record UserDto(int Id, string FullName, string Username, string Role, bool IsActive, DateTime CreatedAtUtc);
public sealed record AuthResponse(string Token, UserDto User);
