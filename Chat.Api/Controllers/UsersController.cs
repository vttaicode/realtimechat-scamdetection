using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Authorize]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<UserSummaryDto>>> GetUsers(CancellationToken ct)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var users = await _db.Users
            .Where(u => u.Id != currentUserId)
            .OrderBy(u => u.DisplayName)
            .Select(u => new UserSummaryDto
            {
                Id = u.Id,
                DisplayName = u.DisplayName,
                Email = u.Email ?? ""
            })
            .ToListAsync(ct);

        return users;
    }
}
