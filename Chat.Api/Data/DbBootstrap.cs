using Microsoft.EntityFrameworkCore;

public static class DbBootstrap
{
    public static async Task EnsureSchemaAsync(AppDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE \"AspNetUsers\" ADD COLUMN IF NOT EXISTS \"BannedUntilUtc\" timestamp with time zone;");
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE \"AspNetUsers\" ADD COLUMN IF NOT EXISTS \"IsPermanentlyBanned\" boolean NOT NULL DEFAULT FALSE;");
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE \"AspNetUsers\" ADD COLUMN IF NOT EXISTS \"BanReason\" text;");
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE \"AspNetUsers\" ADD COLUMN IF NOT EXISTS \"BannedAtUtc\" timestamp with time zone;");

        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE \"Messages\" ADD COLUMN IF NOT EXISTS \"ImageUrl\" text;");

        await db.Database.ExecuteSqlRawAsync(
            "CREATE TABLE IF NOT EXISTS \"BanAppeals\" (" +
            "\"Id\" uuid NOT NULL," +
            "\"UserId\" text NOT NULL," +
            "\"Reason\" text NOT NULL," +
            "\"Status\" integer NOT NULL," +
            "\"DecisionNote\" text NULL," +
            "\"ReviewedById\" text NULL," +
            "\"CreatedAt\" timestamp with time zone NOT NULL," +
            "\"ReviewedAt\" timestamp with time zone NULL," +
            "CONSTRAINT \"PK_BanAppeals\" PRIMARY KEY (\"Id\")," +
            "CONSTRAINT \"FK_BanAppeals_User\" FOREIGN KEY (\"UserId\") REFERENCES \"AspNetUsers\" (\"Id\") ON DELETE CASCADE," +
            "CONSTRAINT \"FK_BanAppeals_ReviewedBy\" FOREIGN KEY (\"ReviewedById\") REFERENCES \"AspNetUsers\" (\"Id\") ON DELETE SET NULL" +
            ");");

        await db.Database.ExecuteSqlRawAsync(
            "CREATE INDEX IF NOT EXISTS \"IX_BanAppeals_UserId_Status\" ON \"BanAppeals\" (\"UserId\", \"Status\");");
    }
}
