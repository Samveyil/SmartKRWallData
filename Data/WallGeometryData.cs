using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;
using SmartKRWallData.Common;
using SmartKRWallData.Validation;

// Геометрия палки. Куда идёт значение:
//   [PalkaParam("…")] — параметр семейства палки (в JSON не попадает);
//   [DataMember]      — JSON в Extensible Storage палки.
// Длины — мм, целые; точки — внутренние единицы Revit.

namespace SmartKRWallData.Data
{
    /// <summary>
    /// Тип элемента геометрии.
    /// </summary>
    public enum GeometryElementType
    {
        /// <summary>
        /// Стена.
        /// </summary>
        Wall,

        /// <summary>
        /// Проём (участок нижней стены находится под проемом).
        /// </summary>
        Opening,

        /// <summary>
        /// Пилон.
        /// </summary>
        Pilon,
    }

    /// <summary>
    /// Точка во внутренних единицах Revit, координаты модели — как XYZ из API: new XYZ(X, Y, Z).
    /// </summary>
    [DataContract]
    public class PointXyz
    {
        public PointXyz() { }

        public PointXyz(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        [DataMember(Name = "x", Order = 0)] public double X { get; set; }
        [DataMember(Name = "y", Order = 1)] public double Y { get; set; }
        [DataMember(Name = "z", Order = 2)] public double Z { get; set; }
    }

    /// <summary>
    /// Общие свойства стены: нижней, основной и верхней.
    /// </summary>
    [DataContract]
    public abstract class GeometryData
    {
        protected GeometryData() { }

        [SetsRequiredMembers]
        protected GeometryData(GeometryElementType elementType, int thickness, int? concreteClass)
        {
            ElementType = elementType;
            Thickness = thickness;
            ConcreteClass = concreteClass;
        }

        private GeometryElementType _elementType;

        /// <summary>
        /// Тип элемента. Хранится в ES.
        /// </summary>
        public required GeometryElementType ElementType { get => _elementType; init => _elementType = value; }

        /// <summary>
        /// В JSON тип пишется текстом («Wall», «Opening», «Pilon»), а не числом.
        /// </summary>
        [DataMember(Name = "elementType", Order = 0)]
        private string ElementTypeJson
        {
            get => _elementType.ToString();
            set => _elementType = (GeometryElementType)Enum.Parse(typeof(GeometryElementType), value);
        }

        /// <summary>
        /// Толщина, мм. Куда хранится — задаёт наследник.
        /// </summary>
        public abstract int Thickness { get; init; }

        /// <summary>
        /// Класс бетона, например 25 — B25. Можно не задавать. Хранится в ES.
        /// </summary>
        [DataMember(Name = "concreteClass", Order = 1, EmitDefaultValue = false)]
        public int? ConcreteClass { get; init; }

        internal virtual List<string> Errors(string name)
        {
            var errors = new List<string>();
            if (Thickness <= 0)
                errors.Add($"{name}: толщина должна быть больше 0 (сейчас {Thickness}).");
            if (ConcreteClass <= 0)
                errors.Add($"{name}: класс бетона должен быть больше 0 (сейчас {ConcreteClass}).");
            return errors;
        }

        private protected static void Elevations(List<string> errors, string name, int? bottom, int? top)
        {
            if (bottom.HasValue && top.HasValue && top <= bottom)
                errors.Add($"{name}: отметка верха ({top}) должна быть выше отметки низа ({bottom}).");
        }
    }

    /// <summary>
    /// Основная стена — стена палки.
    /// Размеры — параметры палки, тип, класс бетона и точки — ES.
    /// </summary>
    [DataContract]
    public sealed class BaseGeometryData : GeometryData
    {
        public BaseGeometryData() { }

        /// <summary>
        /// Без перепада и двухуровневое армирование.
        /// </summary>
        /// <param name="elementType">
        /// Тип элемента.
        /// </param>
        /// <param name="thickness">
        /// OLP_Толщина стены, мм.
        /// </param>
        /// <param name="floorThickness">
        /// Толщина плиты сверху, мм.
        /// </param>
        /// <param name="bottomElevation">
        /// OLP_Отметка низа, мм.
        /// </param>
        /// <param name="topElevation">
        /// OLP_Отметка верха, мм.
        /// </param>
        /// <param name="topDrop">
        /// ПерепадСверху_Толщина, мм. 0 — перепада нет.
        /// </param>
        /// <param name="baseHeight2">
        /// ВысотаОсновы_2этаж, мм. 0 — армирование на один этаж.
        /// </param>
        /// <param name="topDrop2">
        /// ПерепадСверху_2этаж_Толщина, мм. 0 — перепада на 2 этаже нет.
        /// </param>
        /// <param name="sectionPoint">
        /// Точка на разрезе: правый нижний угол стены.
        /// </param>
        /// <param name="nodePoint">
        /// Точка на узле: правый угол торца стены. Можно не задавать.
        /// </param>
        /// <param name="concreteClass">
        /// Класс бетона, например 25 — B25. Можно не задавать.
        /// </param>
        [SetsRequiredMembers]
        public BaseGeometryData(GeometryElementType elementType, int thickness, int floorThickness, int bottomElevation, int topElevation,
            int topDrop, int baseHeight2, int topDrop2, PointXyz sectionPoint, PointXyz nodePoint = null, int? concreteClass = null)
            : base(elementType, thickness, concreteClass)
        {
            FloorThickness = floorThickness;
            BottomElevation = bottomElevation;
            TopElevation = topElevation;
            TopDrop = topDrop;
            BaseHeight2 = baseHeight2;
            TopDrop2 = topDrop2;
            SectionPoint = sectionPoint;
            NodePoint = nodePoint;
        }

        /// <summary>
        /// Без перепада и одноуровневое армирование.
        /// </summary>
        /// <param name="elementType">
        /// Тип элемента.
        /// </param>
        /// <param name="thickness">
        /// OLP_Толщина стены, мм.
        /// </param>
        /// <param name="floorThickness">
        /// Толщина плиты сверху, мм.
        /// </param>
        /// <param name="bottomElevation">
        /// OLP_Отметка низа, мм.
        /// </param>
        /// <param name="topElevation">
        /// OLP_Отметка верха, мм.
        /// </param>
        /// <param name="sectionPoint">
        /// Точка на разрезе: правый нижний угол стены.
        /// </param>
        /// <param name="nodePoint">
        /// Точка на узле: правый угол торца стены. Можно не задавать.
        /// </param>
        /// <param name="concreteClass">
        /// Класс бетона, например 25 — B25. Можно не задавать.
        /// </param>
        [SetsRequiredMembers]
        public BaseGeometryData(GeometryElementType elementType, int thickness, int floorThickness, int bottomElevation, int topElevation,
            PointXyz sectionPoint, PointXyz nodePoint = null, int? concreteClass = null)
            : this(elementType, thickness, floorThickness, bottomElevation, topElevation, 0, 0, 0, sectionPoint, nodePoint, concreteClass) { }

        /// <summary>
        /// OLP_Толщина стены, мм.
        /// </summary>
        [PalkaParam("OLP_Толщина стены", Guid = "a506ea75-dab1-4c28-8921-c59c841ebf70")]
        public required override int Thickness { get; init; }

        /// <summary>
        /// OLP_Отметка низа, мм.
        /// </summary>
        [PalkaParam("OLP_Отметка низа", Guid = "8a58ad74-0e15-499b-bcaf-35b45cd7fc1f")]
        public required int BottomElevation { get; init; }

        /// <summary>
        /// OLP_Отметка верха, мм.
        /// </summary>
        [PalkaParam("OLP_Отметка верха", Guid = "ec353104-09f1-44f4-85cf-1d638dce02d3")]
        public required int TopElevation { get; init; }

        /// <summary>
        /// ПерепадСверху_Толщина, мм.
        /// </summary>
        [PalkaParam("ПерепадСверху_Толщина")]
        public required int TopDrop { get; init; }

        /// <summary>
        /// ВысотаОсновы_2этаж, мм.
        /// </summary>
        [PalkaParam("ВысотаОсновы_2этаж")]
        public required int BaseHeight2 { get; init; }

        /// <summary>
        /// ПерепадСверху_2этаж_Толщина, мм.
        /// </summary>
        [PalkaParam("ПерепадСверху_2этаж_Толщина")]
        public required int TopDrop2 { get; init; }

        /// <summary>
        /// Толщина плиты сверху, мм. Хранится в ES.
        /// </summary>
        [DataMember(Name = "floorThickness", Order = 2)]
        public required int FloorThickness { get; init; }

        /// <summary>
        /// Точка на разрезе: правый нижний угол стены. Хранится в ES.
        /// </summary>
        [DataMember(Name = "sectionPoint", Order = 3)]
        public required PointXyz SectionPoint { get; init; }

        /// <summary>
        /// Точка на узле: правый угол торца стены. Можно не задавать. Хранится в ES.
        /// </summary>
        [DataMember(Name = "nodePoint", Order = 4, EmitDefaultValue = false)]
        public PointXyz NodePoint { get; init; }

        internal override List<string> Errors(string name)
        {
            var errors = base.Errors(name);
            Elevations(errors, name, BottomElevation, TopElevation);
            if (TopDrop < 0)
                errors.Add($"{name}: ПерепадСверху_Толщина не может быть отрицательным (сейчас {TopDrop}).");
            if (BaseHeight2 < 0)
                errors.Add($"{name}: ВысотаОсновы_2этаж не может быть отрицательной (сейчас {BaseHeight2}).");
            if (TopDrop2 < 0)
                errors.Add($"{name}: ПерепадСверху_2этаж_Толщина не может быть отрицательным (сейчас {TopDrop2}).");
            if (SectionPoint == null)
                errors.Add($"{name}: не задана точка на разрезе (SectionPoint).");
            return errors;
        }
    }

    /// <summary>
    /// Нижняя стена — под основной.
    /// Толщина 0 — стены нет. Целиком хранится в ES.
    /// </summary>
    [DataContract]
    public sealed class BotGeometryData : GeometryData
    {
        public BotGeometryData() { }

        /// <param name="elementType">
        /// Тип элемента.
        /// </param>
        /// <param name="thickness">
        /// Толщина, мм. 0 — стены нет.
        /// </param>
        /// <param name="bottomElevation">
        /// Отметка низа, мм. Можно не задавать.
        /// </param>
        /// <param name="topElevation">
        /// Отметка верха, мм. Можно не задавать.
        /// </param>
        /// <param name="concreteClass">
        /// Класс бетона, например 25 — B25. Можно не задавать.
        /// </param>
        [SetsRequiredMembers]
        public BotGeometryData(GeometryElementType elementType, int thickness,
            int? bottomElevation = null, int? topElevation = null, int? concreteClass = null)
            : base(elementType, thickness, concreteClass)
        {
            BottomElevation = bottomElevation;
            TopElevation = topElevation;
        }

        /// <summary>
        /// Нижней стены нет.
        /// </summary>
        public static BotGeometryData None => new BotGeometryData(GeometryElementType.Wall, 0);

        private int _thickness;

        /// <summary>
        /// Толщина, мм. Хранится в ES.
        /// </summary>
        public required override int Thickness { get => _thickness; init => _thickness = value; }

        /// <summary>
        /// Толщина в JSON: сериализатор не видит [DataMember] на override-свойстве.
        /// </summary>
        [DataMember(Name = "thickness", Order = 2)]
        private int ThicknessJson { get => _thickness; set => _thickness = value; }

        /// <summary>
        /// Отметка низа, мм.
        /// </summary>
        [DataMember(Name = "bottomElevation", Order = 3, EmitDefaultValue = false)]
        public int? BottomElevation { get; init; }

        /// <summary>
        /// Отметка верха, мм.
        /// </summary>
        [DataMember(Name = "topElevation", Order = 4, EmitDefaultValue = false)]
        public int? TopElevation { get; init; }

        internal bool Exists => Thickness != 0;

        internal override List<string> Errors(string name)
        {
            if (!Exists)
                return new List<string>();

            var errors = base.Errors(name);
            Elevations(errors, name, BottomElevation, TopElevation);
            return errors;
        }
    }

    /// <summary>
    /// Верхняя стена — над основной.
    /// Толщина 0 — стены нет. Целиком хранится в ES.
    /// </summary>
    [DataContract]
    public sealed class UpGeometryData : GeometryData
    {
        public UpGeometryData() { }

        /// <param name="elementType">
        /// Тип элемента.
        /// </param>
        /// <param name="thickness">
        /// Толщина, мм. 0 — стены нет.
        /// </param>
        /// <param name="bottomElevation">
        /// Отметка низа, мм.
        /// </param>
        /// <param name="topElevation">
        /// Отметка верха, мм.
        /// </param>
        /// <param name="concreteClass">
        /// Класс бетона, например 25 — B25. Можно не задавать.
        /// </param>
        [SetsRequiredMembers]
        public UpGeometryData(GeometryElementType elementType, int thickness,
            int bottomElevation, int topElevation, int? concreteClass = null)
            : base(elementType, thickness, concreteClass)
        {
            BottomElevation = bottomElevation;
            TopElevation = topElevation;
        }

        /// <summary>
        /// Верхней стены нет.
        /// </summary>
        public static UpGeometryData None => new UpGeometryData(GeometryElementType.Wall, 0, 0, 0);

        private int _thickness;

        /// <summary>
        /// Толщина, мм. Хранится в ES.
        /// </summary>
        public required override int Thickness { get => _thickness; init => _thickness = value; }

        /// <summary>
        /// Толщина в JSON: сериализатор не видит [DataMember] на override-свойстве.
        /// </summary>
        [DataMember(Name = "thickness", Order = 2)]
        private int ThicknessJson { get => _thickness; set => _thickness = value; }

        /// <summary>
        /// Отметка низа, мм.
        /// </summary>
        [DataMember(Name = "bottomElevation", Order = 3)]
        public required int BottomElevation { get; init; }

        /// <summary>
        /// Отметка верха, мм.
        /// </summary>
        [DataMember(Name = "topElevation", Order = 4)]
        public required int TopElevation { get; init; }

        internal bool Exists => Thickness != 0;

        internal override List<string> Errors(string name)
        {
            if (!Exists)
                return new List<string>();

            var errors = base.Errors(name);
            Elevations(errors, name, BottomElevation, TopElevation);
            return errors;
        }
    }

    /// <summary>
    /// Геометрия: нижняя, основная и верхняя стены.
    /// Размеры основной стены пишутся в палку, остальное — в ES.
    /// </summary>
    [DataContract]
    public sealed class WallGeometryData
    {
        /// <param name="regionNumber">
        /// Номер участка стены
        /// </param>
        /// <param name="bot">
        /// Нижняя стена. Нет — <see cref="BotGeometryData.None"/>.
        /// </param>
        /// <param name="baseWall">
        /// Основная стена.
        /// </param>
        /// <param name="up">
        /// Верхняя стена. Нет — <see cref="UpGeometryData.None"/>.
        /// </param>
        public WallGeometryData(int regionNumber, BotGeometryData bot, BaseGeometryData baseWall, UpGeometryData up)
        {
            RegionNumber = regionNumber;
            Bot = bot;
            Base = baseWall;
            Up = up;

            // Все стены присвоены — проверяем, что заполнено корректно.
            Validate();
        }

        /// <summary>
        /// Номер участка стены. Хранится в ES.
        /// </summary>
        [DataMember(Name = "regionNumber", Order = 0)]
        public int RegionNumber { get; private set; }

        /// <summary>
        /// Нижняя стена.
        /// </summary>
        public BotGeometryData Bot { get; private set; }

        /// <summary>
        /// Основная стена.
        /// </summary>
        [DataMember(Name = "base", Order = 2)]
        public BaseGeometryData Base { get; private set; }

        /// <summary>
        /// Верхняя стена.
        /// </summary>
        public UpGeometryData Up { get; private set; }

        // В JSON нет стены — нет ключа; при чтении отсутствующая стена — None.

        [DataMember(Name = "bot", Order = 1, EmitDefaultValue = false)]
        private BotGeometryData BotJson { get => Bot != null && Bot.Exists ? Bot : null; set => Bot = value ?? BotGeometryData.None; }

        [DataMember(Name = "up", Order = 3, EmitDefaultValue = false)]
        private UpGeometryData UpJson { get => Up != null && Up.Exists ? Up : null; set => Up = value ?? UpGeometryData.None; }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext _)
        {
            Bot ??= BotGeometryData.None;
            Up ??= UpGeometryData.None;
        }

        /// <summary>
        /// Проверяет все стены и их взаимное положение.
        /// Ошибки — <see cref="VertArmDesignException"/> со списком.
        /// </summary>
        private void Validate() => PalkaRules.ThrowIfAny(Errors());

        /// <summary>
        /// Ошибки списком, без исключения (для чтения из палки).
        /// </summary>
        internal List<string> Errors()
        {
            var errors = new List<string>();

            if (Bot == null)
                errors.Add("Bot: нижняя стена не задана (null). Если её нет — BotGeometryData.None.");
            else
                errors.AddRange(Bot.Errors("Нижняя стена"));

            if (Base == null)
                errors.Add("Base: основная стена не задана (null).");
            else
                errors.AddRange(Base.Errors("Основная стена"));

            if (Up == null)
                errors.Add("Up: верхняя стена не задана (null). Если её нет — UpGeometryData.None.");
            else
                errors.AddRange(Up.Errors("Верхняя стена"));

            // Стены не пересекаются по высоте. Отметки совпадают — плиты между стенами нет.
            if (Base != null)
            {
                if (Bot != null && Bot.Exists && Bot.TopElevation > Base.BottomElevation)
                    errors.Add($"Нижняя стена: отметка верха ({Bot.TopElevation}) выше отметки низа основной стены ({Base.BottomElevation}).");
                if (Up != null && Up.Exists && Up.BottomElevation < Base.TopElevation)
                    errors.Add($"Верхняя стена: отметка низа ({Up.BottomElevation}) ниже отметки верха основной стены ({Base.TopElevation}).");
            }

            if (errors.Count > 0)
                errors.Add($"Уч. стены : {RegionNumber} \n");

            return errors;
        }
    }
}
