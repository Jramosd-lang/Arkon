using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AccesoDatos.Contexto
{
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<SistemaGestionContext>
    {
        public SistemaGestionContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<SistemaGestionContext>();
            var dbPath = Path.Combine(Directory.GetCurrentDirectory(), "arkon_one_design.db");
            optionsBuilder.UseSqlite($"Data Source={dbPath}");

            return new SistemaGestionContext(optionsBuilder.Options);
        }
    }
}
