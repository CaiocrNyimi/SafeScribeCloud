using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.IdentityModel.Tokens.Jwt;
using SafeScribe.API.DTOs;
using SafeScribe.API.Models;
using SafeScribe.API.Data;

namespace SafeScribe.API.Controllers;

[ApiController]
[Route("api/v1/notas")]
[Authorize]
public class NotasController : ControllerBase
{
    private readonly SafeScribeDbContext _db;

    public NotasController(SafeScribeDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    [Authorize(Roles = $"{UserRole.Editor},{UserRole.Admin}")]
    public IActionResult CriarNota(NoteCreateDto dto)
    {
        var userId = int.Parse(User.FindFirst("UserId")!.Value);

        var note = new Note
        {
            Title = dto.Title,
            Content = dto.Content,
            CreatedAt = DateTime.UtcNow,
            UserId = userId
        };

        _db.Notes.Add(note);
        _db.SaveChanges();

        return CreatedAtAction(nameof(ObterNota), new { id = note.Id }, note);
    }

    [HttpGet("{id}")]
    public IActionResult ObterNota(int id)
    {
        var userId = int.Parse(User.FindFirst("UserId")!.Value);
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)!.Value;

        var note = _db.Notes.Find(id);
        if (note == null) return NotFound();

        if (note.UserId != userId && role != UserRole.Admin)
            return Forbid();

        return Ok(note);
    }

    [HttpPut("{id}")]
    public IActionResult AtualizarNota(int id, NoteCreateDto dto)
    {
        var userId = int.Parse(User.FindFirst("UserId")!.Value);
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)!.Value;

        var note = _db.Notes.Find(id);
        if (note == null) return NotFound();

        if (note.UserId != userId && role != UserRole.Admin)
            return Forbid();

        note.Title = dto.Title;
        note.Content = dto.Content;
        _db.SaveChanges();

        return Accepted(note);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = UserRole.Admin)]
    public IActionResult ApagarNota(int id)
    {
        var note = _db.Notes.Find(id);
        if (note == null) return NotFound();

        _db.Notes.Remove(note);
        _db.SaveChanges();

        return NoContent();
    }
}