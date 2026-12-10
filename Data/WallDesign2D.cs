using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using SmartKRWallData.Validation;

// Данные палки целиком: армирование, геометрия, оформление. Заменит VertArmDesign.
// В JSON (ES) — только поля [DataMember]; блок без армирования и отсутствующая стена в JSON не пишутся.

namespace SmartKRWallData.Data
{
    /// <summary>
    /// Данные для построения ВертАрм по одной палке.
    /// </summary>
    [DataContract]
    public sealed class WallDesign2D
    {
        /// <summary>
        /// Версия формата. Увеличивается при несовместимых изменениях.
        /// </summary>
        public const int CurrentSchemaVersion = 1;

        /// <param name="reinforcement">
        /// Армирование.
        /// </param>
        /// <param name="geometry">
        /// Геометрия: нижняя, основная и верхняя стены.
        /// </param>
        /// <param name="drawing">
        /// Оформление: марка, комплект, этаж.
        /// </param>
        public WallDesign2D(ReinforcementData2D reinforcement, WallGeometryData geometry, DrawingInfoData drawing)
        {
            Reinforcement = reinforcement ?? throw new ArgumentNullException(nameof(reinforcement));
            Geometry = geometry ?? throw new ArgumentNullException(nameof(geometry));
            Drawing = drawing ?? throw new ArgumentNullException(nameof(drawing));
            SchemaVersion = CurrentSchemaVersion;

            // Блоки уже проверены своими конструкторами; здесь — связи между ними.
            Validate();
        }

        /// <summary>
        /// Версия формата. Хранится в ES.
        /// </summary>
        [DataMember(Name = "schemaVersion", Order = 0)]
        public int SchemaVersion { get; private set; }

        /// <summary>
        /// Геометрия.
        /// </summary>
        [DataMember(Name = "geometry", Order = 1)]
        public WallGeometryData Geometry { get; private set; }

        /// <summary>
        /// Армирование.
        /// </summary>
        [DataMember(Name = "reinforcement", Order = 2)]
        public ReinforcementData2D Reinforcement { get; private set; }

        /// <summary>
        /// Оформление. Целиком в параметрах палки, в JSON не попадает.
        /// </summary>
        public DrawingInfoData Drawing { get; private set; }

        /// <summary>
        /// Палка — пилон: вычисляется по типу основной стены.
        /// </summary>
        public bool IsPilon => Geometry.Base.ElementType == GeometryElementType.Pilon;

        /// <summary>
        /// Проверяет связи между блоками. Ошибки — <see cref="VertArmDesignException"/> со списком.
        /// </summary>
        private void Validate() => PalkaRules.ThrowIfAny(LinkErrors());

        /// <summary>
        /// Все ошибки списком, без исключения: блоки и связи между ними (для чтения из палки).
        /// </summary>
        internal List<string> Errors()
        {
            var errors = new List<string>();
            errors.AddRange(Reinforcement.Errors());
            errors.AddRange(Geometry.Errors());
            errors.AddRange(LinkErrors());
            return errors;
        }

        private List<string> LinkErrors()
        {
            var errors = new List<string>();

            if (IsPilon)
            {
                var r = Reinforcement;
                errors.AddRange(PalkaRules.PilonNode(PalkaRules.StartEnd, r.StartNode.VertArmTortsa, r.StartNode.GorPka, r.StartNode.Type));
                errors.AddRange(PalkaRules.PilonNode(PalkaRules.EndEnd, r.EndNode.VertArmTortsa, r.EndNode.GorPka, r.EndNode.Type));
            }

            return errors;
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext _)
        {
            // Оформление целиком в параметрах палки — его дочитывает хранилище.
            Drawing ??= new DrawingInfoData("", 0, "");
        }
    }
}
