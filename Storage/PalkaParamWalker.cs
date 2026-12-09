using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Autodesk.Revit.DB;
using SmartKRWallData.Common;
using SmartKRWallData.Data;

// Обход полей [PalkaParam]: запись в параметры семейства палки и чтение из них.
// Общий для VertArmDesignStorage (раздела Design) и WallDesign2DStorage (Data).

namespace SmartKRWallData.Storage
{
    internal static class PalkaParamWalker
    {
        /// <summary>
        /// Пишет все [PalkaParam] объекта и вложенных разделов в палку. Пишет только изменившиеся значения.
        /// Возвращает предупреждения: параметров нет у семейства или они только для чтения.
        /// </summary>
        /// <param name="sectionNamespace">Пространство имён вложенных разделов, в которые заходит обход.</param>
        public static List<string> Write(object root, FamilyInstance palka, bool isPilon, string sectionNamespace)
        {
            var warnings = new List<string>();
            Walk(root, new Context(palka, isPilon, sectionNamespace, warnings), write: true);
            return warnings;
        }

        /// <summary>
        /// Читает [PalkaParam] из палки в объект и вложенные разделы. Вычисляемые свойства (без set) не читаются.
        /// </summary>
        public static void Read(object root, FamilyInstance palka, bool isPilon, string sectionNamespace) =>
            Walk(root, new Context(palka, isPilon, sectionNamespace, new List<string>()), write: false);

        // ---------------- Описание полей (собирается один раз на тип) ----------------

        private sealed class DesignField
        {
            public PropertyInfo Property;

            /// <summary>Параметр палки; null — вложенный раздел.</summary>
            public PalkaParamAttribute Param;

            /// <summary>GUID общего параметра из атрибута (если задан).</summary>
            public Guid? ParamGuid;

            /// <summary>Для вложенного раздела: подстановки в имена его параметров ({end}, {step}, {length}).</summary>
            public KeyValuePair<string, string>[] Tokens;
        }

        private static readonly ConcurrentDictionary<Type, DesignField[]> Fields = new ConcurrentDictionary<Type, DesignField[]>();

        private static DesignField[] GetFields(Type type, string sectionNamespace) => Fields.GetOrAdd(type, t =>
        {
            var list = new List<DesignField>();

            // Параметры палки могут быть и на непубличных свойствах (вычисляемые «.Вкл»),
            // а в разделы заходим только через публичные — служебные свойства для JSON пропускаются.
            foreach (var prop in t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (prop.GetIndexParameters().Length > 0)
                    continue;

                var param = prop.GetCustomAttribute<PalkaParamAttribute>();
                if (param != null)
                {
                    list.Add(new DesignField
                    {
                        Property = prop,
                        Param = param,
                        ParamGuid = System.Guid.TryParse(param.Guid, out var guid) ? guid : (Guid?)null
                    });
                    continue;
                }

                if (prop.GetMethod == null || !prop.GetMethod.IsPublic || !IsSectionType(prop.PropertyType, sectionNamespace))
                    continue;

                var tokens = new List<KeyValuePair<string, string>>();

                var palkaEnd = prop.GetCustomAttribute<PalkaEndAttribute>();
                if (palkaEnd != null)
                    tokens.Add(new KeyValuePair<string, string>("end", palkaEnd.End));

                var zone = prop.GetCustomAttribute<ZoneParamsAttribute>();
                if (zone != null)
                {
                    tokens.Add(new KeyValuePair<string, string>("step", zone.Step));
                    tokens.Add(new KeyValuePair<string, string>("length", zone.Length));
                }

                list.Add(new DesignField { Property = prop, Tokens = tokens.ToArray() });
            }

            return list.ToArray();
        });

        private static bool IsSectionType(Type type, string sectionNamespace) =>
            type.IsClass && type != typeof(string) && type != typeof(PointXyz) && type.Namespace == sectionNamespace;

        // ---------------- Обход ----------------

        private sealed class Context
        {
            public Context(FamilyInstance palka, bool isPilon, string sectionNamespace, List<string> warnings)
                : this(palka, isPilon, sectionNamespace, warnings, new Dictionary<string, string>())
            {
            }

            private Context(FamilyInstance palka, bool isPilon, string sectionNamespace, List<string> warnings,
                Dictionary<string, string> tokens)
            {
                Palka = palka;
                IsPilon = isPilon;
                SectionNamespace = sectionNamespace;
                Warnings = warnings;
                Tokens = tokens;
            }

            public FamilyInstance Palka { get; }
            public bool IsPilon { get; }
            public string SectionNamespace { get; }
            public List<string> Warnings { get; }

            /// <summary>Подстановки в имя параметра: {end}, {step}, {length}.</summary>
            private Dictionary<string, string> Tokens { get; }

            public Context With(KeyValuePair<string, string>[] tokens)
            {
                if (tokens.Length == 0)
                    return this;

                var merged = new Dictionary<string, string>(Tokens);
                foreach (var kv in tokens)
                    merged[kv.Key] = kv.Value;

                return new Context(Palka, IsPilon, SectionNamespace, Warnings, merged);
            }

            public string Resolve(string name) =>
                Tokens.Aggregate(name, (current, kv) => current.Replace("{" + kv.Key + "}", kv.Value));

            /// <summary>Параметр палки: сначала по GUID (если задан), затем по имени.</summary>
            public Parameter Find(DesignField field, string name)
            {
                if (field.ParamGuid.HasValue)
                {
                    var byGuid = Palka.get_Parameter(field.ParamGuid.Value);
                    if (byGuid != null)
                        return byGuid;
                }

                return Palka.LookupParameter(name);
            }
        }

        private static void Walk(object obj, Context context, bool write)
        {
            if (obj == null)
                return;

            foreach (var field in GetFields(obj.GetType(), context.SectionNamespace))
            {
                if (field.Param == null)
                {
                    Walk(field.Property.GetValue(obj), context.With(field.Tokens), write);
                    continue;
                }

                if (field.Param.WallOnly && context.IsPilon)
                    continue;

                if (write)
                    WriteParam(obj, field, context);
                else
                    ReadParam(obj, field, context);
            }
        }

        private static void WriteParam(object obj, DesignField field, Context context)
        {
            var name = context.Resolve(field.Param.Name);
            var parameter = context.Find(field, name);

            if (parameter == null)
            {
                context.Warnings.Add($"У палки нет параметра «{name}».");
                return;
            }

            if (parameter.IsReadOnly)
            {
                context.Warnings.Add($"Параметр палки «{name}» доступен только для чтения.");
                return;
            }

            var value = field.Property.GetValue(obj);

            // Строка в числовой параметр (например, номер секции в семействе — число):
            // переводим без единиц, пустую пропускаем.
            if (value is string str && parameter.StorageType != StorageType.String)
            {
                if (string.IsNullOrWhiteSpace(str))
                    return;

                if (!double.TryParse(str.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
                {
                    context.Warnings.Add($"Параметр палки «{name}» числовой, значение «{str}» не число.");
                    return;
                }

                value = parameter.StorageType == StorageType.Integer ? (object)(int)Math.Round(parsed) : parsed;
            }

            switch (parameter.StorageType)
            {
                case StorageType.String:
                    var text = value?.ToString() ?? "";
                    if ((parameter.AsString() ?? "") != text)
                        parameter.Set(text);
                    break;

                case StorageType.Integer:
                    var intValue = value is bool b ? (b ? 1 : 0) : Convert.ToInt32(value);
                    if (parameter.AsInteger() != intValue)
                        parameter.Set(intValue);
                    break;

                case StorageType.Double:
                    // int — длина в мм (переводим во внутренние единицы), double — число без единиц.
                    var doubleValue = value is bool flag ? (flag ? 1d : 0d)
                        : value is double number ? number
                        : Convert.ToDouble(value).FromMillimeters();
                    if (Math.Abs(parameter.AsDouble() - doubleValue) > 1e-9)
                        parameter.Set(doubleValue);
                    break;

                default:
                    context.Warnings.Add($"Параметр палки «{name}»: неожиданный тип {parameter.StorageType}.");
                    break;
            }
        }

        private static void ReadParam(object obj, DesignField field, Context context)
        {
            var prop = field.Property;
            if (!prop.CanWrite)
                return;

            var parameter = context.Find(field, context.Resolve(field.Param.Name));
            if (parameter == null)
                return;

            if (prop.PropertyType == typeof(bool))
            {
                var on = parameter.StorageType == StorageType.Double
                    ? Math.Abs(parameter.AsDouble()) > 1e-9
                    : parameter.AsInteger() != 0;
                prop.SetValue(obj, on);
            }
            else if (prop.PropertyType == typeof(int))
            {
                var value = parameter.StorageType == StorageType.Double
                    ? (int)Math.Round(parameter.AsDouble().ToMillimeters())
                    : parameter.AsInteger();
                prop.SetValue(obj, value);
            }
            else if (prop.PropertyType == typeof(double))
            {
                var value = parameter.StorageType == StorageType.Double
                    ? parameter.AsDouble()
                    : parameter.AsInteger();
                prop.SetValue(obj, value);
            }
            else if (prop.PropertyType == typeof(string))
            {
                prop.SetValue(obj, parameter.StorageType == StorageType.String
                    ? parameter.AsString() ?? ""
                    : parameter.AsValueString() ?? "");
            }
        }
    }
}
