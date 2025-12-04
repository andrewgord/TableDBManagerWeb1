using System.Collections.Generic;

namespace TableDBManager.Models
{
    public class Row
    {
        public List<string> Values { get; set; }

        // 🔹 Додай цей конструктор
        public Row(List<string> values)
        {
            Values = values;
        }

        // 🔹 Також переконайся, що є конструктор без параметрів
        public Row()
        {
            Values = new List<string>();
        }
    }
}
