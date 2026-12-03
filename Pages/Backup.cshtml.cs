using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages;

public class BackupModel : PageModel
{
    private readonly AppDb _db;
    public BackupModel(AppDb db) => _db = db;

    public string? DbFileName { get; set; }
    public long DbSize { get; set; }
    public DateTime? DbModified { get; set; }

    public void OnGet()
    {
        var path = _db.Database.GetDbConnection().DataSource;
        if (!string.IsNullOrWhiteSpace(path) && System.IO.File.Exists(path))
        {
            DbFileName = Path.GetFileName(path);
            DbSize = new FileInfo(path).Length;
            DbModified = System.IO.File.GetLastWriteTime(path);
        }
    }

    public async Task<IActionResult> OnGetDownloadAsync()
    {
        var temp = Path.Combine(Path.GetTempPath(), $"inspection-{Guid.NewGuid():N}.db");
        try
        {
            var source = (SqliteConnection)_db.Database.GetDbConnection();
            if (source.State != ConnectionState.Open) await source.OpenAsync();

            using (var destination = new SqliteConnection($"Data Source={temp};Pooling=False"))
            {
                await destination.OpenAsync();
                source.BackupDatabase(destination);
            }

            var bytes = await System.IO.File.ReadAllBytesAsync(temp);
            return File(bytes, "application/octet-stream", $"inspection-{DateTime.Now:yyyyMMdd-HHmm}.db");
        }
        finally
        {
            if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp);
        }
    }
}
