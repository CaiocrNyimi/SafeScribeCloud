using Microsoft.EntityFrameworkCore;
using SafeScribe.API.Models;

namespace SafeScribe.API.Data
{
    public class SafeScribeDbContext : DbContext
    {
        public SafeScribeDbContext(DbContextOptions<SafeScribeDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Note> Notes { get; set; }
    }
}