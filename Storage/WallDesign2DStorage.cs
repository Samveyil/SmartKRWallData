using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using SmartKRWallData.Data;
using SmartKRWallData.Validation;

// Чтение и запись WallDesign2D в палку: поля [PalkaParam] — в параметры семейства,
// поля [DataMember] — JSON в Extensible Storage. Своя схема ES, отдельно от VertArmDesign,
// пока оба формата живут рядом.

namespace SmartKRWallData.Storage
{
    public static class WallDesign2DStorage
    {
        public static readonly Guid SchemaGuid = new Guid("6c1f3b2e-8d47-4a95-b0e2-3f7d9a5c1e84");
        public const string SchemaName = "OLP_WallDesign2D";
        public const string DataField = "Data";

        private static readonly string SectionNamespace = typeof(WallDesign2D).Namespace;

        /// <summary>
        /// Есть ли у палки данные WallDesign2D в ES.
        /// </summary>
        public static bool HasDesign(Element palka) => ReadJson(palka) != null;

        /// <summary>
        /// Записывает данные в палку. Вызывать внутри открытой транзакции.
        /// Пилон или стена в геометрии (Base.ElementType) должен совпадать с семейством палки.
        /// Пишет только изменившиеся значения. Возвращает предупреждения: параметров нет у семейства
        /// или они только для чтения. Несовпадение пилона — <see cref="VertArmDesignException"/>.
        /// </summary>
        public static IList<string> Write(FamilyInstance palka, WallDesign2D design)
        {
            if (palka == null)
                throw new ArgumentNullException(nameof(palka));
            if (design == null)
                throw new ArgumentNullException(nameof(design));
            if (!palka.Document.IsModifiable)
                throw new InvalidOperationException("WallDesign2DStorage.Write: вызывайте внутри открытой транзакции.");

            var familyIsPilon = VertArmDesignStorage.IsPilonFamily(palka);
            var pilonError = PilonMismatch(design, familyIsPilon);
            if (pilonError != null)
                throw new VertArmDesignException(new[] { pilonError });

            var warnings = PalkaParamWalker.Write(design, palka, familyIsPilon, SectionNamespace);

            var json = WallDesign2DJson.ToJson(design);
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
        /// Значения не проверяются при чтении: палку с неверными данными (например, поправленными вручную)
        /// всё равно можно открыть. Ошибки — в <paramref name="errors"/> (пустой — всё верно).
        /// Неверный JSON — <see cref="FormatException"/>.
        /// </summary>
        public static WallDesign2D Read(FamilyInstance palka, out IList<string> errors)
        {
            if (palka == null)
                throw new ArgumentNullException(nameof(palka));

            errors = new List<string>();
            var json = ReadJson(palka);
            if (json == null)
                return null;

            var design = WallDesign2DJson.FromJson(json);
            var familyIsPilon = VertArmDesignStorage.IsPilonFamily(palka);
            PalkaParamWalker.Read(design, palka, familyIsPilon, SectionNamespace);

            var list = design.Errors();
            var pilonError = PilonMismatch(design, familyIsPilon);
            if (pilonError != null)
                list.Insert(0, pilonError);
            errors = list;

            return design;
        }

        /// <summary>
        /// Удаляет данные ES палки (параметры семейства не трогает). Внутри открытой транзакции.
        /// </summary>
        public static void Delete(Element palka)
        {
            if (palka == null)
                throw new ArgumentNullException(nameof(palka));
            if (!palka.Document.IsModifiable)
                throw new InvalidOperationException("WallDesign2DStorage.Delete: вызывайте внутри открытой транзакции.");

            var schema = Schema.Lookup(SchemaGuid);
            if (schema != null && palka.GetEntity(schema).IsValid())
                palka.DeleteEntity(schema);
        }

        private static string PilonMismatch(WallDesign2D design, bool familyIsPilon)
        {
            if (design.IsPilon == familyIsPilon)
                return null;

            return familyIsPilon
                ? "Палка — пилон (семейство «…Пилон»), а в геометрии Base.ElementType не Pilon."
                : "Палка — стена, а в геометрии Base.ElementType = Pilon.";
        }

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
            builder.SetDocumentation("Данные стены для построения ВертАрм по палке (JSON).");
            builder.AddSimpleField(DataField, typeof(string));

            return builder.Finish();
        }
    }
}
