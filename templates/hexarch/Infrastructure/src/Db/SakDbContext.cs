using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.Db.Model;
using Microsoft.EntityFrameworkCore;

namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.Db;

internal class SakDbContext(DbContextOptions<SakDbContext> dbContextOption)
    : DbContext(dbContextOption)
{
    public DbSet<SakEntity> Saker { get; init; }
}
