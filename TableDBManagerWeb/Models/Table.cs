using System;
using System.Collections.Generic;
using System.Linq;

namespace TableDBManager.Models
{
    public class Table
    {
        public string Name { get; set; }
        public List<Field> Fields { get; set; } = new List<Field>();
        public List<Row> Rows { get; set; } = new List<Row>();

        public void AddRow(List<string> values)
        {
            if (values.Count != Fields.Count)
                throw new Exception($"Кількість значень ({values.Count}) не збігається з кількістю полів ({Fields.Count}).");

            for (int i = 0; i < Fields.Count; i++)
            {
                var field = Fields[i];
                var value = values[i];

                // Валідація за типом
                if (!DataValidator.Validate(field.Type, value))
                    throw new Exception($"Некоректне значення '{value}' для типу {field.Type} (поле: {field.Name}).");
            }

            // Якщо всі значення пройшли перевірку — додаємо рядок
            Rows.Add(new Row(values));
        }


        public static Table Union(Table a, Table b)
        {
            if (a.Fields.Count != b.Fields.Count)
                throw new Exception("Таблиці мають різну кількість полів.");

            for (int i = 0; i < a.Fields.Count; i++)
            {
                if (a.Fields[i].Type != b.Fields[i].Type)
                    throw new Exception("Типи полів не збігаються.");
            }

            // ✅ правильна ініціалізація через фігурні дужки
            var result = new Table
            {
                Name = $"{a.Name}_union_{b.Name}"
            };

            // 🔹 Створюємо копії полів
            foreach (var f in a.Fields)
                result.Fields.Add(new Field(f.Name, f.Type));

            // 🔹 Створюємо копії рядків (щоб не посилатись на старі)
            foreach (var row in a.Rows)
                result.Rows.Add(new Row(new List<string>(row.Values)));

            foreach (var row in b.Rows)
                result.Rows.Add(new Row(new List<string>(row.Values)));

            return result;
        }
    }
}
