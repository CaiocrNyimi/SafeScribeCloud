using Xunit;
using Microsoft.EntityFrameworkCore;
using SafeScribe.API.Data;
using SafeScribe.API.Models;

namespace SafeScribe.Testes.Models
{
    public class UserCrudTests
    {
        private SafeScribeDbContext GetDbContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<SafeScribeDbContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .Options;
            return new SafeScribeDbContext(options);
        }

        [Fact]
        public void CanCreateAndReadUser()
        {
            var db = GetDbContext(nameof(CanCreateAndReadUser));
            var user = new User { Username = "caio", PasswordHash = "123", Role = "user" };
            db.Users.Add(user);
            db.SaveChanges();

            var saved = db.Users.FirstOrDefault(u => u.Username == "caio");
            Assert.NotNull(saved);
            Assert.Equal("user", saved.Role);
        }

        [Fact]
        public void CanUpdateUserRole()
        {
            var db = GetDbContext(nameof(CanUpdateUserRole));
            var user = new User { Username = "caio", PasswordHash = "123", Role = "user" };
            db.Users.Add(user);
            db.SaveChanges();

            user.Role = "admin";
            db.Users.Update(user);
            db.SaveChanges();

            var updated = db.Users.First(u => u.Username == "caio");
            Assert.Equal("admin", updated.Role);
        }

        [Fact]
        public void CanDeleteUser()
        {
            var db = GetDbContext(nameof(CanDeleteUser));
            var user = new User { Username = "caio", PasswordHash = "123", Role = "user" };
            db.Users.Add(user);
            db.SaveChanges();

            db.Users.Remove(user);
            db.SaveChanges();

            var deleted = db.Users.FirstOrDefault(u => u.Username == "caio");
            Assert.Null(deleted);
        }
    }
}