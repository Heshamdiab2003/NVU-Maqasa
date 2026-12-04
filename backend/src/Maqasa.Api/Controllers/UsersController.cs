using Maqasa.Domain.Entities;
using Maqasa.Domain.Repositories;
using Maqasa.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Maqasa.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public sealed class UsersController(
    IUserRepository userRepo,
    IUnitOfWork unitOfWork,
    AuthService authService) : ControllerBase
{
    private static readonly HashSet<string> ValidRoles = ["Admin", "Staff", "Student"];

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> GetAll(CancellationToken ct)
    {
        var users = await userRepo.GetAllAsync(ct);
        return Ok(users.Select(u => new UserDto(u.Id, u.FullName, u.Username, u.Role, u.IsActive, u.CreatedAtUtc)).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<UserDto>> CreateUser([FromBody] CreateUserRequest req, CancellationToken ct)
    {
        if (!ValidRoles.Contains(req.Role))
            return BadRequest(new { message = "الدور غير صالح. الأدوار المتاحة: Admin, Staff, Student." });

        var existing = await userRepo.GetByUsernameAsync(req.Username.Trim(), ct);
        if (existing is not null)
            return Conflict(new { message = "اسم المستخدم مسجل بالفعل." });

        var user = new AppUser
        {
            FullName = req.FullName.Trim(),
            Username = req.Username.Trim(),
            PasswordHash = authService.HashPassword(req.Password),
            Role = req.Role,
            IsActive = true
        };

        await userRepo.AddAsync(user, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Ok(new UserDto(user.Id, user.FullName, user.Username, user.Role, user.IsActive, user.CreatedAtUtc));
    }

    [HttpPut("{id:int}/role")]
    public async Task<ActionResult<UserDto>> UpdateUserRole(int id, [FromBody] UpdateUserRoleRequest req, CancellationToken ct)
    {
        if (!ValidRoles.Contains(req.Role))
            return BadRequest(new { message = "الدور غير صالح." });

        var user = await userRepo.GetByIdAsync(id, ct);
        if (user is null) return NotFound();

        user.Role = req.Role;
        user.IsActive = req.IsActive;
        userRepo.Update(user);
        await unitOfWork.SaveChangesAsync(ct);

        return Ok(new UserDto(user.Id, user.FullName, user.Username, user.Role, user.IsActive, user.CreatedAtUtc));
    }
}

public sealed record CreateUserRequest(string FullName, string Username, string Password, string Role);
public sealed record UpdateUserRoleRequest(string Role, bool IsActive);
