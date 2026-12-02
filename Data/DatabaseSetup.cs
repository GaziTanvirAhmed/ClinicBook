using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace ClinicBook.Data;

// Brings the database up to date when the app starts: a new database is created,
// and an older one gets only the changes it is missing. Existing data is kept.
public static class DatabaseSetup
{
    public static void Migrate(ApplicationDbContext db)
    {
        // Early versions of this app made the database without migrations.
        // Such a file has tables but no migration history, so it cannot be updated safely.
        var creator = db.GetService<IRelationalDatabaseCreator>();
        if (creator.Exists() && creator.HasTables() && !db.Database.GetAppliedMigrations().Any())
        {
            throw new InvalidOperationException(
                "The database file was made by an older version of ClinicBook, before database migrations existed. " +
                "Stop the app, delete the file (clinicbook.db and its -shm and -wal files) and start again. " +
                "A new database is created with sample data. From now on, updates keep your data.");
        }

        db.Database.Migrate();
    }
}
