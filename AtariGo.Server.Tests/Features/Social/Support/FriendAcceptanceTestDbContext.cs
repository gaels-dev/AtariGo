using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Features.Social.Support;

internal sealed class FriendAcceptanceTestDbContext : AtariGoDbContext
{
    public FriendAcceptanceTestDbContext(DbContextOptions<AtariGoDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Friendship>().ToTable(table => table.UseSqlOutputClause(false));
        modelBuilder.Entity<FriendRequest>().ToTable(table => table.UseSqlOutputClause(false));
    }
}
