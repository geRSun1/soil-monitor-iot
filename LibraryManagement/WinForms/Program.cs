using LibraryManagement.Business;
using LibraryManagement.DataAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryManagement.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        // Composition root: khởi tạo và nối ba tầng bằng constructor injection.
        var services = new ServiceCollection();
        string path = Environment.GetEnvironmentVariable("LIBRARY_DB_PATH")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "LibraryManagement", "library.db");
        path = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        services.AddDbContextFactory<LibraryDbContext>(options => options.UseSqlite(
            new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true }.ToString()));
        services.AddSingleton<UserSession>();
        services.AddSingleton<ILibraryService, LibraryService>();
        services.AddTransient<LoginForm>();
        services.AddTransient<MainForm>();
        using var provider = services.BuildServiceProvider();
        try
        {
            provider.GetRequiredService<ILibraryService>().Initialize();
            // Đăng xuất quay lại login. Mọi service nghiệp vụ đều kiểm tra session.
            while (true)
            {
                using var login = provider.GetRequiredService<LoginForm>();
                if (login.ShowDialog() != DialogResult.OK) break;
                using var main = provider.GetRequiredService<MainForm>();
                Application.Run(main);
                provider.GetRequiredService<UserSession>().SignOut();
                if (!main.LoggedOut) break;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Không thể mở ứng dụng.\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
