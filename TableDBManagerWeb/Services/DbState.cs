using TableDBManager.Models;

namespace TableDBManagerWeb.Services;

public class DbState
{
    public Database Db { get; private set; } = new();
    public Table? CurrentTable { get; set; }

    private readonly string _path;

    public DbState(IWebHostEnvironment env)
    {
        _path = Path.Combine(env.ContentRootPath, "database.json");
        Db = Database.Load(_path);
    }

    public void Save() => Db.Save(_path);
    public void Load() => Db = Database.Load(_path);
}
