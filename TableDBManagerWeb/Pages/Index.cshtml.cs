using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TableDBManager.Models;
using TableDBManagerWeb.Services;

namespace TableDBManagerWeb.Pages
{
    public class IndexModel : PageModel
    {
        private readonly DbState _state;
        public IndexModel(DbState state) => _state = state;

        public List<Table> Tables => _state.Db.Tables;
        public Table? CurrentTable => _state.CurrentTable;

        // Create table
        [BindProperty] public string? NewTableName { get; set; }
        [BindProperty] public string? FieldsSpec { get; set; }

        // Union
        [BindProperty] public string? UnionA { get; set; }
        [BindProperty] public string? UnionB { get; set; }

        // --- Edit support ---
        [BindProperty] public int? EditIndex { get; set; }                // індекс редагованого рядка
        [BindProperty] public List<string>? EditValues { get; set; }      // значення полів у формі редагування

        [TempData] public string? Msg { get; set; }
        [TempData] public string? Err { get; set; }

        public void OnGet() { }

        public IActionResult OnPostSelect(string selected)
        {
            _state.CurrentTable = _state.Db.Tables.FirstOrDefault(t => t.Name == selected);
            if (_state.CurrentTable == null) Err = "Table not found.";
            return RedirectToPage();
        }

        public IActionResult OnPostCreateTable()
        {
            if (string.IsNullOrWhiteSpace(NewTableName))
            {
                Err = "Enter table name.";
                return RedirectToPage();
            }
            if (string.IsNullOrWhiteSpace(FieldsSpec))
            {
                Err = "Specify fields like: id:integer;price:real;name:string";
                return RedirectToPage();
            }

            var t = new Table { Name = NewTableName.Trim() };

            string[] allowed = { "integer", "real", "char", "string", "textfile", "integerinvl" };

            var parts = FieldsSpec.Split(';', StringSplitOptions.RemoveEmptyEntries);
            foreach (var p in parts)
            {
                var kv = p.Split(':', StringSplitOptions.RemoveEmptyEntries);
                if (kv.Length != 2) continue;

                var fname = kv[0].Trim();
                var ftypeLower = kv[1].Trim().ToLower();

                if (!allowed.Contains(ftypeLower))
                {
                    Err = $"Unknown type '{kv[1].Trim()}'. Allowed: {string.Join(", ", allowed)}";
                    return RedirectToPage();
                }

                t.Fields.Add(new Field(fname, ftypeLower));
            }

            if (t.Fields.Count == 0)
            {
                Err = "No valid fields parsed. Use format name:type;name:type";
                return RedirectToPage();
            }

            if (_state.Db.Tables.Any(x => x.Name == t.Name))
            {
                Err = $"Table '{t.Name}' already exists.";
                return RedirectToPage();
            }

            _state.Db.Tables.Add(t);
            _state.CurrentTable = t;
            _state.Save();
            Msg = $"Table '{t.Name}' created.";
            return RedirectToPage();
        }

        public IActionResult OnPostAddRowFielded()
        {
            if (_state.CurrentTable is null)
            {
                Err = "Select table first.";
                return RedirectToPage();
            }

            var values = new List<string>();
            foreach (var f in _state.CurrentTable.Fields)
            {
                var key = $"Field_{f.Name}";
                var value = Request.Form[key].ToString()?.Trim() ?? "";
                values.Add(value);
            }

            try
            {
                _state.CurrentTable.AddRow(values);
                _state.Save();
                Msg = "Row added.";
            }
            catch (Exception ex)
            {
                Err = ex.Message;
            }
            return RedirectToPage();
        }

        public IActionResult OnPostStartEdit(int row)
        {
            if (_state.CurrentTable is null)
            {
                Err = "Select table first.";
                return RedirectToPage();
            }
            if (row < 0 || row >= _state.CurrentTable.Rows.Count)
            {
                Err = "Row not found.";
                return RedirectToPage();
            }

            EditIndex = row;
            EditValues = _state.CurrentTable.Rows[row].Values.ToList();
            // Повертаємось на цю ж сторінку без редіректу, щоб відрендерити форму з даними
            return Page();
        }

        public IActionResult OnPostCancelEdit()
        {
            EditIndex = null;
            EditValues = null;
            return RedirectToPage();
        }

        public IActionResult OnPostSaveEdit()
        {
            if (_state.CurrentTable is null)
            {
                Err = "Select table first.";
                return RedirectToPage();
            }
            if (EditIndex is null || EditValues is null)
            {
                Err = "Nothing to save.";
                return RedirectToPage();
            }

            var t = _state.CurrentTable;
            var idx = EditIndex.Value;

            if (idx < 0 || idx >= t.Rows.Count)
            {
                Err = "Row not found.";
                return RedirectToPage();
            }

            // Валідація кожного поля
            for (int i = 0; i < t.Fields.Count; i++)
            {
                var input = (i < EditValues.Count ? EditValues[i] : "") ?? "";
                var field = t.Fields[i];

                try
                {
                    if (!DataValidator.Validate(field.Type, input))
                    {
                        Err = $"Invalid value '{input}' for type {field.Type} (field: {field.Name}).";
                        // Залишаємося на сторінці у режимі редагування зі збереженими введеними значеннями
                        return Page();
                    }
                }
                catch (Exception ex)
                {
                    Err = ex.Message;
                    return Page();
                }
            }

            // Оновлюємо
            t.Rows[idx].Values = EditValues.ToList();
            _state.Save();

            Msg = "Row updated.";
            EditIndex = null;
            EditValues = null;
            return RedirectToPage();
        }

        public IActionResult OnPostDelete(string name)
        {
            var t = _state.Db.Tables.FirstOrDefault(x => x.Name == name);
            if (t != null)
            {
                _state.Db.Tables.Remove(t);
                if (_state.CurrentTable?.Name == name) _state.CurrentTable = null;
                _state.Save();
                Msg = $"Table '{name}' deleted.";
            }
            else Err = "Nothing to delete.";
            return RedirectToPage();
        }

        public IActionResult OnPostUnion()
        {
            var a = _state.Db.Tables.FirstOrDefault(t => t.Name == UnionA);
            var b = _state.Db.Tables.FirstOrDefault(t => t.Name == UnionB);
            if (a == null || b == null)
            {
                Err = "Choose both tables for union.";
                return RedirectToPage();
            }

            try
            {
                var res = Table.Union(a, b);
                string baseName = $"{a.Name}_union_{b.Name}";
                string newName = baseName;
                int i = 1;
                while (_state.Db.Tables.Any(t => t.Name == newName))
                    newName = $"{baseName}_{i++}";
                res.Name = newName;

                _state.Db.Tables.Add(res);
                _state.CurrentTable = res;
                _state.Save();
                Msg = $"Union created: {newName}";
            }
            catch (Exception ex)
            {
                Err = ex.Message;
            }

            return RedirectToPage();
        }

        public IActionResult OnPostSave()
        {
            _state.Save();
            Msg = "Database saved to database.json";
            return RedirectToPage();
        }

        public IActionResult OnPostLoad()
        {
            _state.Load();
            if (_state.CurrentTable is not null)
                _state.CurrentTable = _state.Db.Tables.FirstOrDefault(t => t.Name == _state.CurrentTable.Name);
            Msg = "Database loaded from database.json";
            return RedirectToPage();
        }
    }
}
