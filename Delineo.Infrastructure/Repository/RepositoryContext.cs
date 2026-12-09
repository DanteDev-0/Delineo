using Delineo.Core.Model;
using Microsoft.EntityFrameworkCore;

namespace Delineo.Infrastructure.Repository
{
    public class RepositoryContext(DbContextOptions<RepositoryContext> options) : DbContext(options)
    {
        public DbSet<CeramicArtifact> CeramicArtifacts { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<CeramicArtifact>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.Property(x => x.InventoryCode)
                      .IsRequired()
                      .HasMaxLength(50);

                entity.HasIndex(x => x.InventoryCode)
                      .IsUnique();

                entity.ComplexProperty(x => x.ManualMeasures);
                entity.ComplexProperty(x => x.CalculatedMeasures);
            });
        }
    }
}
