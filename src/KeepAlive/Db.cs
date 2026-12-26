using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace KeepAlive;

public class Project
{
    public int Id { get; set; }
    [MaxLength(100)] public required string Name { get; set; }
    [MaxLength(500)] public required string Url { get; set; }
    public DateTime? LastPingUtc { get; set; }
    [MaxLength(200)] public string? LastResult { get; set; }
}

public class Db(DbContextOptions<Db> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
}
