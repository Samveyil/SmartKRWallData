using System;
using System.Collections.Generic;
using System.Linq;
using SmartKRWallData.Design;

namespace SmartKRWallData.Validation
{
    /// <summary>
    /// Правила для параметров армирования палки.
    /// </summary>
    internal static class PalkaRules
    {
        public static void ThrowIfAny(List<string> errors)
        {
            if (errors.Count > 0)
                throw new VertArmDesignException(errors);
        }

        public static List<string> VertArm(int diameter, int row2Diameter, int step)
        {
            var errors = new List<string>();
            NotNegative(errors, "ВертАрм_Диаметр", diameter);
            NotNegative(errors, "ВертАрм_2ряд_Диаметр", row2Diameter);
            if (diameter > 0)
                PositiveWith(errors, "ВертАрм_Шаг", step, "диаметре", diameter);
            return errors;
        }

        public static List<string> VertArmDop(int diameter, int row2Diameter, int tortsaDiameter)
        {
            var errors = new List<string>();
            NotNegative(errors, "ВертАрм_Доп_Диаметр", diameter);
            NotNegative(errors, "ВертАрм_Доп_2ряд_Диаметр", row2Diameter);
            NotNegative(errors, "ВертАрмТорца_Доп_Диаметр", tortsaDiameter);
            return errors;
        }

        public static List<string> VertArmTortsa(int diameter, int step, int offset, int countInRow, int countPerEdge)
        {
            var errors = new List<string>();
            NotNegative(errors, "ВертАрмТорца_Диаметр", diameter);

            if (diameter > 0)
            {
                PositiveWith(errors, "ВертАрмТорца_Шаг", step, "диаметре", diameter);
                PositiveWith(errors, "ВертАрмТорца_КоличВРяду", countInRow, "диаметре", diameter);
                PositiveWith(errors, "ВертАрмТорца_КоличНаТорец", countPerEdge, "диаметре", diameter);
                NotNegative(errors, "ВертАрмТорца_Отступ", offset);
            }

            return errors;
        }

        /// <summary>«Начало» / «Конец» — как в именах параметров палки.</summary>
        public const string StartEnd = "Начало";
        public const string EndEnd = "Конец";

        /// <summary>
        /// Узел: есть, если в нём ВертАрмТорца или ГорПка. Диаметр ГорПка берётся из ГорАрм.
        /// </summary>
        public static List<string> Node(string end, bool vertArmTortsa, bool gorPka, string type,
            int vertArmTortsaDiameter, int gorArmDiameter)
        {
            var errors = new List<string>();
            if (!vertArmTortsa && !gorPka)
                return errors;

            if (vertArmTortsa && vertArmTortsaDiameter <= 0)
                errors.Add($"ВертАрмТорца_{end}.Вкл: включён, а ВертАрмТорца_Диаметр = {vertArmTortsaDiameter}.");
            if (gorPka && gorArmDiameter <= 0)
                errors.Add($"ГорПка_{end}.Вкл: включён, а ГорАрм нет (ГорАрм_Диаметр = {gorArmDiameter}); диаметр ГорПка берётся из ГорАрм.");
            if (!DesignValues.NodeTypes.Contains(type))
                errors.Add($"Узел «{end}»: тип «{type}» — допустимо: {string.Join(", ", DesignValues.NodeTypes)}.");

            return errors;
        }

        /// <summary>
        /// Узел пилона: только ВертАрмТорца, без ГорПка, тип «Торец».
        /// </summary>
        public static List<string> PilonNode(string end, bool vertArmTortsa, bool gorPka, string type)
        {
            var errors = new List<string>();
            if (gorPka)
                errors.Add($"ГорПка_{end}.Вкл: у пилона ГорПка нет.");
            if (vertArmTortsa && type != DesignValues.NodeTorets)
                errors.Add($"Узел «{end}»: у пилона тип только «{DesignValues.NodeTorets}» (сейчас «{type}»).");
            return errors;
        }

        public static List<string> GorArm(int diameter, int step, int offset, int offsetFromEdge)
        {
            var errors = new List<string>();
            NotNegative(errors, "ГорАрм_Диаметр", diameter);
            if (diameter > 0)
            {
                PositiveWith(errors, "ГорАрм_Шаг", step, "диаметре", diameter);
                NotNegative(errors, "ГорАрм_Отступ", offset);
                NotNegative(errors, "ГорАрм_ОтступОтТорца", offsetFromEdge);
            }
            return errors;
        }

        public static List<string> Zone(string name, int length, int step, int gorArmDiameter)
        {
            var errors = new List<string>();
            NotNegative(errors, name + ": длина", length);
            if (length > 0)
            {
                PositiveWith(errors, name + ": шаг", step, "длине", length);
                if (gorArmDiameter <= 0)
                    errors.Add($"{name}: задана (длина {length}), а ГорАрм нет (ГорАрм_Диаметр = {gorArmDiameter}).");
            }
            return errors;
        }

        public static List<string> VertPka(int diameter, int step)
        {
            var errors = new List<string>();
            NotNegative(errors, "ВертПка_Диаметр", diameter);
            if (diameter > 0)
                PositiveWith(errors, "Шаг ВертПка", step, "диаметре", diameter);
            return errors;
        }

        public static List<string> Diameter(string name, int diameter)
        {
            var errors = new List<string>();
            NotNegative(errors, name, diameter);
            return errors;
        }

        // ---------------- Поля ES: ряды, выпуски, симметрия ----------------

        /// <summary>
        /// Ряд ВертАрм: форма, сторона анкеровки (только для 101_Г), выпуск.
        /// При выпуске нужна длина (для 101_Г выпуск невозможен), без выпуска — отступ от верха плиты.
        /// </summary>
        public static List<string> VertArmRow(string name, string form, string anchorSide, bool starterBars,
            int starterLength, int offsetFromTopOfSlab)
        {
            var errors = new List<string>();
            OneOf(errors, name + ".Form", form, DesignValues.VertForms);
            // Сторона анкеровки учитывается только у Г-стержня 101_Г.
            if (form == DesignValues.Form101G)
                OneOf(errors, name + ".AnchorSide", anchorSide, DesignValues.AnchorSides);

            if (starterBars)
            {
                if (form == DesignValues.Form101G)
                    errors.Add($"{name}.StarterBars: для формы 101_Г выпуск невозможен.");
                else if (starterLength <= 0)
                    errors.Add($"{name}.StarterLength: при выпуске должна быть больше 0 (сейчас {starterLength}).");
            }
            else
            {
                NotNegative(errors, name + ".OffsetFromTopOfSlab", offsetFromTopOfSlab);
            }

            return errors;
        }

        /// <summary>
        /// Ряд ВертАрм_Доп: форма и выпуск (задаётся только длиной; для 101_Г — 0).
        /// </summary>
        public static List<string> DopRow(string name, string form, int starterLength)
        {
            var errors = new List<string>();
            OneOf(errors, name + ".Form", form, DesignValues.VertForms);
            errors.AddRange(LengthStarter(name, form, starterLength));
            return errors;
        }

        /// <summary>
        /// Симметричное доп. армирование задаётся 1 рядом. 2 ряд можно не заполнять (диаметр 0),
        /// а если заполнен — он должен совпадать с 1 рядом по диаметру, форме и выпуску.
        /// </summary>
        public static List<string> DopSymmetry(string name, bool symmetrical, int row1Diameter, int row2Diameter,
            string row1Form, string row2Form, int row1StarterLength, int row2StarterLength)
        {
            var errors = new List<string>();
            if (!symmetrical)
                return errors;

            if (row1Diameter <= 0)
                errors.Add($"{name}.Symmetrical = true: ВертАрм_Доп_Диаметр должен быть больше 0 (сейчас {row1Diameter}).");

            if (row2Diameter <= 0)
                return errors;

            if (row2Diameter != row1Diameter)
                errors.Add($"{name}.Symmetrical = true: ВертАрм_Доп_2ряд_Диаметр должен быть 0 или равен ВертАрм_Доп_Диаметр " +
                           $"(сейчас {row1Diameter} и {row2Diameter}).");
            if (row1Form != row2Form)
                errors.Add($"{name}.Symmetrical = true: формы рядов должны совпадать (1 ряд «{row1Form}», 2 ряд «{row2Form}»).");
            if (row1StarterLength != row2StarterLength)
                errors.Add($"{name}.Symmetrical = true: длины выпуска рядов должны совпадать " +
                           $"(1 ряд {row1StarterLength}, 2 ряд {row2StarterLength}).");
            return errors;
        }

        /// <summary>
        /// Выпуск ВертАрм_Доп / ВертАрмТорца: задаётся только длиной (0 — нет), для 101_Г — 0.
        /// </summary>
        public static List<string> LengthStarter(string name, string form, int starterLength)
        {
            var errors = new List<string>();
            if (starterLength < 0)
                errors.Add($"{name}.StarterLength: не может быть отрицательной (сейчас {starterLength}).");
            else if (form == DesignValues.Form101G && starterLength != 0)
                errors.Add($"{name}.StarterLength: для формы 101_Г должна быть 0 (сейчас {starterLength}).");
            return errors;
        }

        /// <summary>
        /// Ряд задан там, где его быть не должно (например, ВертАрм нет).
        /// </summary>
        public static List<string> RowNotExpected(string name, bool isSet, string reason)
        {
            var errors = new List<string>();
            if (isSet)
                errors.Add($"{name}: задан, а {reason}.");
            return errors;
        }

        public static List<string> NotNegative(string name, int value)
        {
            var errors = new List<string>();
            NotNegative(errors, name, value);
            return errors;
        }

        private static void OneOf(List<string> errors, string name, string value, IReadOnlyList<string> allowed)
        {
            if (!allowed.Contains(value))
                errors.Add($"{name}: «{value}» — допустимо: {string.Join(", ", allowed)}.");
        }

        private static void NotNegative(List<string> errors, string name, int value)
        {
            if (value < 0)
                errors.Add($"{name}: не может быть отрицательным (сейчас {value}).");
        }

        private static void PositiveWith(List<string> errors, string name, int value, string what, int whatValue)
        {
            if (value <= 0)
                errors.Add($"{name}: должен быть больше 0 при {what} {whatValue} (сейчас {value}).");
        }
    }
}
