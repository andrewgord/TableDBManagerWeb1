using System;
using System.IO;
using System.Text.RegularExpressions;

namespace TableDBManager.Models
{
    // =========================================================
    //  DataValidator — модуль перевірки коректності введених даних
    //  Підтримувані типи: integer, real, char, string, textfile, integerinvl
    //  (увага: ВСЕ в нижньому регістрі)
    // =========================================================
    public static class DataValidator
    {
        public static bool Validate(string type, string value)
        {
            if (value == null) return false;
            value = value.Trim();

            switch (type.ToLower()) // усе зводимо до lowercase
            {
                case "integer":
                    return int.TryParse(value, out _);

                case "real":
                    // Дозволяємо кому або крапку
                    return double.TryParse(
                        value.Replace(',', '.'),
                        System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out _
                    );

                case "char":
                    return value.Length == 1 && !char.IsWhiteSpace(value[0]);

                case "string":
                    return true;

                case "textfile":
                    // НАЙПРОСТІШЕ: приймаємо будь-яке текстове значення
                    // Щоб перевіряти існування файлу, заміни на File.Exists(...)
                    return true;

                case "integerinvl":
                    return ValidateIntegerInterval(value);

                default:
                    throw new Exception($"Невідомий тип: {type}");
            }
        }

        // Перевірка формату [a,b] для integerinvl
        private static bool ValidateIntegerInterval(string value)
        {
            // Приклади допустимих значень: [1,10], [ -5 , 7 ]
            var m = Regex.Match(value, @"^\s*\[\s*(-?\d+)\s*,\s*(-?\d+)\s*\]\s*$");
            if (!m.Success) return false;

            int a = int.Parse(m.Groups[1].Value);
            int b = int.Parse(m.Groups[2].Value);
            return a <= b;
        }
    }
}
