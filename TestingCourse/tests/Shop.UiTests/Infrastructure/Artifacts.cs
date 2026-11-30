namespace Shop.UiTests.Infrastructure;

/// <summary>Каталог діагностичних артефактів (trace, скриншоти, HTML сторінки).</summary>
public static class Artifacts
{
    public static string Directory
    {
        get
        {
            var dir = Environment.GetEnvironmentVariable("UI_ARTIFACTS_DIR")
                      ?? Path.Combine(AppContext.BaseDirectory, "ui-artifacts");
            System.IO.Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static string PathFor(string testName, string extension) =>
        Path.Combine(Directory, $"{testName}-{DateTime.UtcNow:yyyyMMddHHmmss}.{extension}");
}
