using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Mapping;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHouse.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AccountController(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register(RegisterDto dto)
    {
        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FullName = dto.FullName
        };

        var result = await users.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return IdentityProblem(result);

        await signIn.SignInAsync(user, isPersistent: false);
        return Created("/api/users/me", user.ToUserDto());
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserDto>> Login(LoginDto dto)
    {
        var user = await users.FindByEmailAsync(dto.Email);
        var result = user is null
            ? Microsoft.AspNetCore.Identity.SignInResult.Failed
            : await signIn.PasswordSignInAsync(user, dto.Password, dto.RememberMe, false);

        if (result.Succeeded)
            return Ok(user!.ToUserDto());

        return Problem(
            result.IsLockedOut ? "Account temporarily locked." : "Invalid email or password.",
            statusCode: result.IsLockedOut ? StatusCodes.Status423Locked : StatusCodes.Status401Unauthorized);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return NoContent();
    }

    [HttpPost("password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
    {
        if (await users.GetUserAsync(User) is not { } user) return Unauthorized();

        var result = await users.ChangePasswordAsync(user, dto.OldPassword, dto.NewPassword);
        if (!result.Succeeded)
            return IdentityProblem(result);

        await signIn.RefreshSignInAsync(user);
        return NoContent();
    }

    private ActionResult IdentityProblem(IdentityResult result)
    {
        foreach (var e in result.Errors) ModelState.AddModelError(e.Code, e.Description);
        return ValidationProblem(ModelState);
    }
}
