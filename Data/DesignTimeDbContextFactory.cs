using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClinicBook.Data;

// Used only by the "dotnet ef" command-line tool, when it makes a migration.
// It lets the tool build the database model without starting the whole web app
// (starting the app would also run the migrations and add sample data).
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite("DataSource=design-time-only.db")
            .Options;
        return new ApplicationDbContext(options);
    }
}
