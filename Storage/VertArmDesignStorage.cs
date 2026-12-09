using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using SmartKRWallData.Common;
using SmartKRWallData.Data;
using SmartKRWallData.Design;
using SmartKRWallData.Validation;

// Чтение и запись VertArmDesign в палку: поля [PalkaParam] — в параметры семейства,
// остальное — JSON в Extensible Storage. Схема ES должна быть одинаковой во всех плагинах,
// поэтому её определение живёт только здесь.

namespace SmartKRWallData.Storage
{
    public static class VertArmDesignStorage
    {
        public static readonly Guid SchemaGuid = new Guid("ddfbc3a2-b594-4a28-a7a6-9f6064f4977a");
        public const string SchemaName = "OLP_VertArmDesign";
        public const string DataField = "Data";

        /// <summary>Есть ли у палки данные ВертАрм в ES.</summary>
        public static bool HasDesign(Element palka) => ReadJson(palka) != null;

        /// <summary>
        /// Проверяет данные для этой палки и возвращает список ошибок (пустой — всё верно).
        /// <see cref="VertArmDesign.IsPilon"/> (из геометрии: Base.ElementType) сверяется с семейством палки.
        /// Удобно вызвать перед <see cref="Write"/>, чтобы показать ошибки пользователю.
        /// </summary>
        public static IList<string> Validate(FamilyInstance palka, VertArmDesign design)
        {
            if (palka == null)
                throw new ArgumentNullException(nameof(palka));

            var errors = VertArmDesignRules.Validate(design);

            var familyIsPilon = IsPilonFamily(palka);
            if (design != null && design.IsPilon != familyIsPilon)
                errors.Insert(0, familyIsPilon
                    ? "Палка — пилон (семейство «…Пилон»), а в геометрии Base.ElementType не Pilon."
                    : "Палка — стена, а в геометрии Base.ElementType = Pilon.");

            return errors;
        }

        /// <summary>
        /// Записывает данные в палку. Вызывать внутри открытой транзакции, иначе <see cref="System.InvalidOperationException"/>.
        /// <see cref="VertArmDesign.IsPilon"/> должен совпадать с семейством. Пишет только изменившиеся значения.
        /// Возвращает предупреждения: параметры, которых нет у семейства или которые доступны только для чтения.
        /// Некорректные данные — <see cref="VertArmDesignException"/> со списком ошибок.
        /// </summary>
        public static IList<string> Write(FamilyInstance palka, VertArmDesign design)
        {
            if (palka == null)
                throw new ArgumentNullException(nameof(palka));
            if (!palka.Document.IsModifiable)
                throw new InvalidOperationException("VertArmDesignStorage.Write: вызывайте внутри открытой транзакции.");

            var errors = Validate(palka, design);
            if (errors.Count > 0)
                throw new VertArmDesignException(errors);

            design.SchemaVersion = VertArmDesign.CurrentSchemaVersion;

            var warnings = PalkaParamWalker.Write(design, palka, design.IsPilon, SectionNamespace);

            var json = VertArmDesignJson.ToJson(design);
            if (ReadJson(palka) != json)
            {
                var entity = new Entity(GetOrCreateSchema());
                entity.Set(DataField, json);
                palka.SetEntity(entity);
            }

            return warnings;
        }

        /// <summary>
        /// Читает данные палки: ES + параметры семейства. null — у палки нет данных в ES.
        /// <see cref="VertArmDesign.IsPilon"/> заполняется по семейству. Неверный JSON — <see cref="FormatException"/>.
        /// </summary>
        public static VertArmDesign Read(FamilyInstance palka)
        {
            if (palka == null)
                throw new ArgumentNullException(nameof(palka));

            var json = ReadJson(palka);
            if (json == null)
                return null;

            var design = VertArmDesignJson.FromJson(json);
            design.IsPilon = IsPilonFamily(palka);
            PalkaParamWalker.Read(design, palka, design.IsPilon, SectionNamespace);

            return design;
        }

        /// <summary>Удаляет данные ES палки (параметры семейства не трогает). Внутри открытой транзакции.</summary>
        public static void Delete(Element palka)
        {
            if (palka == null)
                throw new ArgumentNullException(nameof(palka));
            if (!palka.Document.IsModifiable)
                throw new InvalidOperationException("VertArmDesignStorage.Delete: вызывайте внутри открытой транзакции.");

            var schema = Schema.Lookup(SchemaGuid);
            if (schema != null && palka.GetEntity(schema).IsValid())
                palka.DeleteEntity(schema);
        }

        /// <summary>Пилон — семейство палки с «Пилон» в имени (как в окне «Создать ВертАрм»).</summary>
        public static bool IsPilonFamily(FamilyInstance palka) =>
            palka.Symbol.FamilyName.IndexOf("Пилон", StringComparison.OrdinalIgnoreCase) >= 0;

        private static string ReadJson(Element palka)
        {
            var schema = Schema.Lookup(SchemaGuid);
            if (schema == null)
                return null;

            var entity = palka.GetEntity(schema);
            if (!entity.IsValid())
                return null;

            var json = entity.Get<string>(DataField);
            return string.IsNullOrWhiteSpace(json) ? null : json;
        }

        private static Schema GetOrCreateSchema()
        {
            var schema = Schema.Lookup(SchemaGuid);
            if (schema != null)
                return schema;

            // Public: писать и читать могут любые плагины, VendorId не требуется.
            var builder = new SchemaBuilder(SchemaGuid);
            builder.SetSchemaName(SchemaName);
            builder.SetReadAccessLevel(AccessLevel.Public);
            builder.SetWriteAccessLevel(AccessLevel.Public);
            builder.SetDocumentation("Данные для построения ВертАрм по палке (JSON).");
            builder.AddSimpleField(DataField, typeof(string));

            return builder.Finish();
        }

        private static readonly string SectionNamespace = typeof(VertArmDesign).Namespace;
    }
}
