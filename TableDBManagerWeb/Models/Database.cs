using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace TableDBManager.Models
{
    public class Database
    {
        public List<Table> Tables { get; set; } = new List<Table>();

        // Збереження бази у JSON-файл
        public void Save(string path)
        {
            var json = JsonSerializer.Serialize(
                this,
                new JsonSerializerOptions { WriteIndented = true }
            );
            File.WriteAllText(path, json);
        }

        // Завантаження бази з JSON-файлу
        public static Database Load(string path)
        {
            if (!File.Exists(path))
            {
                // якщо файл ще не створений — повертаємо нову пусту базу
                return new Database();
            }

            var json = File.ReadAllText(path);
            var db = JsonSerializer.Deserialize<Database>(json);
            return db ?? new Database();
        }
    }
}
