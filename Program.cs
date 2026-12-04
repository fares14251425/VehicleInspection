using System.Data;
using System.Net;
using System.Net.Sockets;
using Microsoft.EntityFrameworkCore;
using VehicleInspection;

namespace VehicleInspection;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // وضع الويب للتجربة أو التشغيل على سيرفر:
        // VehicleInspection.exe --web --urls http://localhost:5000
        var webOnly = args.Any(a =>
            a.Equals("--web", StringComparison.OrdinalIgnoreCase) ||
            a.StartsWith("--urls", StringComparison.OrdinalIgnoreCase));

        if (webOnly)
        {
            BuildApp(args, null, null).Run();
            return;
        }

        // --browser: نجبر البرنامج يفتح في المتصفح (لو الجهاز مفيهوش WebView2 Runtime).
        var forceBrowser = args.Any(a =>
            a.Equals("--browser", StringComparison.OrdinalIgnoreCase));

        // وضع الديسكتوب: نشغل السيرفر محليًا ونعرض الواجهة جوه نافذة WebView2.
        var port = GetFreePort();
        var url = $"http://127.0.0.1:{port}";
        var app = BuildApp(Array.Empty<string>(), url, ResolveContentRoot());
        app.StartAsync().GetAwaiter().GetResult();

        try
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new DesktopWindow(url, forceBrowser));
        }
        finally
        {
            try
            {
                app.StopAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            }
            catch
            {
                // لا نعطّل غلق التطبيق لو السيرفر اتوقف بالفعل.
            }
        }
    }

    private static WebApplication BuildApp(string[] args, string? url, string? contentRoot)
    {
        var builder = contentRoot is null
            ? WebApplication.CreateBuilder(args)
            : WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = args,
                ContentRootPath = contentRoot,
                EnvironmentName = Environments.Production
            });

        if (!string.IsNullOrWhiteSpace(url))
            builder.WebHost.UseUrls(url);

        builder.Services.AddRazorPages();

        // قاعدة البيانات دايمًا جوه فولدر البرنامج، عشان تتنقل مع الفولدر لأي جهاز.
        var dbPath = Path.Combine(builder.Environment.ContentRootPath, "inspection.db");
        builder.Services.AddDbContext<AppDb>(o => o.UseSqlite($"Data Source={dbPath}"));

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            db.Database.EnsureCreated();

            // نخلي قاعدة البيانات ملف واحد بس (من غير ملفات WAL/SHM) عشان النسخ يبقى سهل.
            var connection = db.Database.GetDbConnection();
            var wasClosed = connection.State != ConnectionState.Open;
            if (wasClosed) connection.Open();
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "PRAGMA journal_mode=DELETE;";
                cmd.ExecuteScalar();
            }
            if (wasClosed) connection.Close();

            // قواعد البيانات القديمة اتعملت قبل إضافة عمود المقطورة، فبنضيفه لو مش موجود.
            var hasTrailerColumn = db.Database
                .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_table_info('Departures') WHERE name = 'TrailerId'")
                .AsEnumerable().FirstOrDefault() > 0;
            if (!hasTrailerColumn)
                db.Database.ExecuteSqlRaw("ALTER TABLE Departures ADD COLUMN TrailerId INTEGER NULL");

            // ترقية قواعد البيانات القديمة بالحقول والجداول الجديدة (الكود، الكاوتش، العدادات).
            AddColumnIfMissing(db, "Vehicles", "Code", "TEXT NULL");
            AddColumnIfMissing(db, "Vehicles", "Model", "TEXT NULL");
            AddColumnIfMissing(db, "Vehicles", "Brand", "TEXT NULL");
            AddColumnIfMissing(db, "Vehicles", "Color", "TEXT NULL");
            AddColumnIfMissing(db, "Vehicles", "Engine", "TEXT NULL");
            AddColumnIfMissing(db, "Vehicles", "AxleCount", "INTEGER NULL");
            AddColumnIfMissing(db, "Vehicles", "SpareCount", "INTEGER NULL");
            AddColumnIfMissing(db, "Departures", "DriverPhone", "TEXT NULL");

            db.Database.ExecuteSqlRaw("""
                CREATE TABLE IF NOT EXISTS "VehicleTires" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_VehicleTires" PRIMARY KEY AUTOINCREMENT,
                    "VehicleId" INTEGER NOT NULL,
                    "Position" TEXT NOT NULL,
                    "PositionLabel" TEXT NOT NULL,
                    "Axle" TEXT NULL,
                    "SerialNo" TEXT NULL,
                    "Brand" TEXT NULL,
                    "Size" TEXT NULL,
                    "SortOrder" INTEGER NOT NULL,
                    "UpdatedAt" TEXT NULL,
                    CONSTRAINT "FK_VehicleTires_Vehicles_VehicleId" FOREIGN KEY ("VehicleId") REFERENCES "Vehicles" ("Id") ON DELETE CASCADE
                );
                """);
            db.Database.ExecuteSqlRaw("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_VehicleTires_VehicleId_Position\" ON \"VehicleTires\" (\"VehicleId\", \"Position\");");
            db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_Vehicles_Code\" ON \"Vehicles\" (\"Code\");");

            db.Database.ExecuteSqlRaw("""
                CREATE TABLE IF NOT EXISTS "OdometerReadings" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_OdometerReadings" PRIMARY KEY AUTOINCREMENT,
                    "VehicleId" INTEGER NOT NULL,
                    "ReadingDate" TEXT NOT NULL,
                    "Value" INTEGER NOT NULL,
                    "Note" TEXT NULL,
                    "CreatedAt" TEXT NOT NULL,
                    CONSTRAINT "FK_OdometerReadings_Vehicles_VehicleId" FOREIGN KEY ("VehicleId") REFERENCES "Vehicles" ("Id") ON DELETE CASCADE
                );
                """);
            db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_OdometerReadings_VehicleId_ReadingDate\" ON \"OdometerReadings\" (\"VehicleId\", \"ReadingDate\");");

            db.Database.ExecuteSqlRaw("""
                CREATE TABLE IF NOT EXISTS "VehiclePairs" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_VehiclePairs" PRIMARY KEY AUTOINCREMENT,
                    "CarId" INTEGER NOT NULL,
                    "TrailerId" INTEGER NOT NULL,
                    CONSTRAINT "FK_VehiclePairs_Vehicles_CarId" FOREIGN KEY ("CarId") REFERENCES "Vehicles" ("Id") ON DELETE CASCADE,
                    CONSTRAINT "FK_VehiclePairs_Vehicles_TrailerId" FOREIGN KEY ("TrailerId") REFERENCES "Vehicles" ("Id") ON DELETE CASCADE
                );
                """);
            db.Database.ExecuteSqlRaw("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_VehiclePairs_CarId\" ON \"VehiclePairs\" (\"CarId\");");
            db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_VehiclePairs_TrailerId\" ON \"VehiclePairs\" (\"TrailerId\");");

            db.Database.ExecuteSqlRaw("""
                CREATE TABLE IF NOT EXISTS "Drivers" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_Drivers" PRIMARY KEY AUTOINCREMENT,
                    "Name" TEXT NOT NULL,
                    "Phone" TEXT NULL
                );
                """);
            db.Database.ExecuteSqlRaw("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Drivers_Name\" ON \"Drivers\" (\"Name\");");

            db.Database.ExecuteSqlRaw("""
                CREATE TABLE IF NOT EXISTS "DriverVehicles" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_DriverVehicles" PRIMARY KEY AUTOINCREMENT,
                    "DriverId" INTEGER NOT NULL,
                    "VehicleId" INTEGER NOT NULL,
                    CONSTRAINT "FK_DriverVehicles_Drivers_DriverId" FOREIGN KEY ("DriverId") REFERENCES "Drivers" ("Id") ON DELETE CASCADE,
                    CONSTRAINT "FK_DriverVehicles_Vehicles_VehicleId" FOREIGN KEY ("VehicleId") REFERENCES "Vehicles" ("Id") ON DELETE CASCADE
                );
                """);
            db.Database.ExecuteSqlRaw("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_DriverVehicles_DriverId_VehicleId\" ON \"DriverVehicles\" (\"DriverId\", \"VehicleId\");");

            Seed.Run(db);
        }

        app.UseStaticFiles();
        app.UseRouting();

        // بوابة كلمة السر: كل الصفحات محتاجة دخول ما عدا صفحة الدخول والملفات الثابتة.
        app.Use(async (context, next) =>
        {
            var path = context.Request.Path;
            if (path.StartsWithSegments("/Login") ||
                path.StartsWithSegments("/css") ||
                path.StartsWithSegments("/js") ||
                path.StartsWithSegments("/favicon.ico") ||
                path.StartsWithSegments("/favicon.svg") ||
                path.StartsWithSegments("/_framework"))
            {
                await next();
                return;
            }

            if (!AppAuth.IsSignedIn(context))
            {
                var returnUrl = context.Request.Path + context.Request.QueryString;
                context.Response.Redirect($"/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
                return;
            }

            await next();
        });

        app.MapRazorPages();
        return app;
    }

    private static string ResolveContentRoot()
    {
        var baseDir = AppContext.BaseDirectory;
        if (File.Exists(Path.Combine(baseDir, "wwwroot", "css", "site.css")))
            return baseDir;

        var cwd = Directory.GetCurrentDirectory();
        if (File.Exists(Path.Combine(cwd, "wwwroot", "css", "site.css")))
            return cwd;

        return baseDir;
    }

    private static int GetFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }

    private static bool ColumnExists(AppDb db, string table, string column) =>
        db.Database
            .SqlQueryRaw<int>($"SELECT COUNT(*) AS Value FROM pragma_table_info('{table}') WHERE name = '{column}'")
            .AsEnumerable().FirstOrDefault() > 0;

    private static void AddColumnIfMissing(AppDb db, string table, string column, string sqlType)
    {
        if (!ColumnExists(db, table, column))
            db.Database.ExecuteSqlRaw($"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" {sqlType}");
    }
}
