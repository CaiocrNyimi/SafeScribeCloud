using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.IdentityModel.Tokens.Jwt;
using SafeScribe.API.DTOs;
using SafeScribe.API.Models;
using SafeScribe.API.Services;
using SafeScribe.API.Data;

namespace SafeScribe.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly SafeScribeDbContext _db;
    private readonly ITokenService _tokenService;
    private readonly ITokenBlacklistService _blacklistService;

    public AuthController(SafeScribeDbContext db, ITokenService tokenService, ITokenBlacklistService blacklistService)
    {
        _db = db;
        _tokenService = tokenService;
        _blacklistService = blacklistService;
    }

    [HttpPost("registrar")]
    public IActionResult Registrar(UserRegisterDto dto)
    {
        if (_db.Users.Any(u => u.Username == dto.Username))
            return Conflict("Usuário já existe.");

        var user = new User
        {
            Username = dto.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = dto.Role
        };

        _db.Users.Add(user);
        _db.SaveChanges();

        return Created("", new { message = "Usuário registrado com sucesso.", user.Id });
    }

    [HttpPost("login")]
    public IActionResult Login(LoginRequestDto dto)
    {
        var user = _db.Users.FirstOrDefault(u => u.Username == dto.Username);
        if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            return Unauthorized("Credenciais inválidas.");

        var token = _tokenService.GenerateToken(user);
        return Ok(new { token });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var jti = User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        if (jti != null)
        {
            await _blacklistService.AddToBlacklistAsync(jti);
            return Accepted(new { message = "Logout realizado com sucesso." });
        }

        return BadRequest("Token inválido.");
    }

    [HttpGet]
    [Authorize]
    public IActionResult GetAll()
    {
        return Ok(_db.Users.Select(u => new { u.Id, u.Username, u.Role }));
    }

    [HttpPut("{id}")]
    [Authorize]
    public IActionResult Update(int id, UserUpdateDto dto)
    {
        var user = _db.Users.Find(id);
        if (user == null) return NotFound();

        var currentUserId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
        var currentUserRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

        if (currentUserId != id && currentUserRole != UserRole.Admin)
            return Forbid("Você só pode editar seu próprio usuário.");

        if (!string.IsNullOrEmpty(dto.Password))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

        if (!string.IsNullOrEmpty(dto.Role) && currentUserRole == UserRole.Admin)
            user.Role = dto.Role;

        _db.SaveChanges();
        return Ok(new { message = "Usuário atualizado." });
    }

    [HttpDelete("{id}")]
    [Authorize]
    public IActionResult Delete(int id)
    {
        var user = _db.Users.Find(id);
        if (user == null) return NotFound();

        var currentUserId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
        var currentUserRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

        if (currentUserId != id && currentUserRole != UserRole.Admin)
            return Forbid("Você só pode excluir seu próprio usuário.");

        _db.Users.Remove(user);
        _db.SaveChanges();
        return Ok(new { message = "Usuário excluído." });
    }
}