using Xunit;
using Microsoft.EntityFrameworkCore;
using SafeScribe.API.Data;
using SafeScribe.API.Models;

namespace SafeScribe.Testes.Models
{
    public class NoteCrudTests
    {
        private SafeScribeDbContext GetDbContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<SafeScribeDbContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .Options;

            var db = new SafeScribeDbContext(options);
            db.Users.Add(new User { Username = "caio", PasswordHash = "123", Role = "user" });
            db.SaveChanges();
            return db;
        }

        [Fact]
        public void CanCreateAndReadNote()
        {
            var db = GetDbContext(nameof(CanCreateAndReadNote));
            var note = new Note { Title = "Teste", Content = "Conteúdo", UserId = db.Users.First().Id };
            db.Notes.Add(note);
            db.SaveChanges();

            var saved = db.Notes.FirstOrDefault(n => n.Title == "Teste");
            Assert.NotNull(saved);
            Assert.Equal("Conteúdo", saved.Content);
        }

        [Fact]
        public void CanUpdateNoteContent()
        {
            var db = GetDbContext(nameof(CanUpdateNoteContent));
            var note = new Note { Title = "Teste", Content = "Conteúdo", UserId = db.Users.First().Id };
            db.Notes.Add(note);
            db.SaveChanges();

            note.Content = "Atualizado";
            db.Notes.Update(note);
            db.SaveChanges();

            var updated = db.Notes.First(n => n.Title == "Teste");
            Assert.Equal("Atualizado", updated.Content);
        }

        [Fact]
        public void CanDeleteNote()
        {
            var db = GetDbContext(nameof(CanDeleteNote));
            var note = new Note { Title = "Teste", Content = "Conteúdo", UserId = db.Users.First().Id };
            db.Notes.Add(note);
            db.SaveChanges();

            db.Notes.Remove(note);
            db.SaveChanges();

            var deleted = db.Notes.FirstOrDefault(n => n.Title == "Teste");
            Assert.Null(deleted);
        }
    }
}