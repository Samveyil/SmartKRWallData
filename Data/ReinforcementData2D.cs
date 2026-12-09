using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using SmartKRWallData.Common;
using SmartKRWallData.Design;
using SmartKRWallData.Validation;

namespace SmartKRWallData.Data
{
    /// <summary>
    /// Армирование в параметрах семейства палки, по блокам. Все блоки обязательные; блок без армирования —
    /// <c>XxxData.None</c>. Неверные значения — <see cref="VertArmDesignException"/>.
    /// Флаги «.Вкл» вычисляются: диаметр (длина зоны) > 0 — элемент есть.
    /// </summary>
    [DataContract]
    public sealed class ReinforcementData2D
    {
        /// <param name="vertArm">
        /// Вертикальное армирование.
        /// </param>
        /// <param name="vertArmDop">
        /// Дополнительное вертикальное армирование.
        /// </param>
        /// <param name="vertArmTortsa">
        /// Армирование торца.
        /// </param>
        /// <param name="gorArm">
        /// Горизонтальное армирование.
        /// </param>
        /// <param name="gorPka">
        /// Горизонтальный П-стержень; пока пустой — <see cref="GorPkaData.None"/>.
        /// </param>
        /// <param name="vertPka">
        /// Вертикальный П-стержень / хомут.
        /// </param>
        /// <param name="shpilka">
        /// Шпильки.
        /// </param>
        /// <param name="startNode">
        /// Узел в начале линии палки. Нет — <see cref="NodeData.None"/>.
        /// </param>
        /// <param name="endNode">
        /// Узел в конце линии палки. Нет — <see cref="NodeData.None"/>.
        /// </param>
        public ReinforcementData2D(
            VertArmData vertArm,
            VertArmDopData vertArmDop,
            VertArmTortsaData vertArmTortsa,
            GorArmData gorArm,
            GorPkaData gorPka,
            VertPkaData vertPka,
            ShpilkaData shpilka,
            NodeData startNode,
            NodeData endNode)
        {
            VertArm = vertArm;
            VertArmDop = vertArmDop;
            VertArmTortsa = vertArmTortsa;
            GorArm = gorArm;
            GorPka = gorPka;
            VertPka = vertPka;
            Shpilka = shpilka;
            StartNode = startNode;
            EndNode = endNode;

            // Все блоки присвоены — проверяем, что заполнено корректно.
            Validate();
        }

        /// <summary>
        /// Вертикальное армирование.
        /// </summary>
        /// <remarks>
        /// None для перемычек над проемами, где верт. арм. из хомутов или двух П-к
        /// </remarks>
        public VertArmData VertArm { get; private set; }

        /// <summary>
        /// Дополнительное вертикальное армирование.
        /// </summary>
        /// <remarks>
        /// Когда верхняя стена тоньше нижней, и не подходит Z-ый стержень
        /// </remarks>
        public VertArmDopData VertArmDop { get; private set; }

        /// <summary>
        /// Армирование торца.
        /// </summary>
        public VertArmTortsaData VertArmTortsa { get; private set; }

        /// <summary>
        /// Горизонтальное армирование.
        /// </summary>
        public GorArmData GorArm { get; private set; }

        /// <summary>
        /// Горизонтальный П-стержень; пока пустой.
        /// </summary>
        public GorPkaData GorPka { get; private set; }

        /// <summary>
        /// Вертикальный П-стержень / хомут.
        /// </summary>
        public VertPkaData VertPka { get; private set; }

        /// <summary>
        /// Шпильки.
        /// </summary>
        public ShpilkaData Shpilka { get; private set; }

        /// <summary>
        /// Узел в начале линии палки.
        /// </summary>
        [PalkaEnd("Начало")]
        public NodeData StartNode { get; private set; }

        /// <summary>
        /// Узел в конце линии палки.
        /// </summary>
        [PalkaEnd("Конец")]
        public NodeData EndNode { get; private set; }

        /// <summary>
        /// ГорПка_Диаметр: пока равен диаметру ГорАрм, если ГорПка есть хотя бы в одном узле.
        /// </summary>
        [PalkaParam("ГорПка_Диаметр", WallOnly = true)]
        internal int GorPkaDiameter => StartNode?.GorPka == true || EndNode?.GorPka == true ? GorArm?.Diameter ?? 0 : 0;

        // ---------- ES ----------
        // Блок без армирования в JSON не пишется (нет ключа); при чтении отсутствующий блок — None.
        // Пока в JSON только ВертАрм и ВертАрм_Доп; остальные блоки будут добавлены.

        [DataMember(Name = "vertArm", Order = 0, EmitDefaultValue = false)]
        private VertArmData VertArmJson
        {
            get => VertArm == null || VertArm.IsNone ? null : VertArm;
            set => VertArm = value ?? VertArmData.None;
        }

        [DataMember(Name = "vertArmDop", Order = 1, EmitDefaultValue = false)]
        private VertArmDopData VertArmDopJson
        {
            // Доп. армирование торца может быть и без рядов — тогда блок тоже пишется.
            get => VertArmDop == null || (VertArmDop.IsNone && VertArmDop.TortsaDiameterStart == 0 && VertArmDop.TortsaDiameterEnd == 0)
                ? null : VertArmDop;
            set => VertArmDop = value ?? VertArmDopData.None;
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext _)
        {
            VertArm ??= VertArmData.None;
            VertArmDop ??= VertArmDopData.None;
            VertArmTortsa ??= VertArmTortsaData.None;
            GorArm ??= GorArmData.None;
            GorPka ??= GorPkaData.None;
            VertPka ??= VertPkaData.None;
            Shpilka ??= ShpilkaData.None;
            StartNode ??= NodeData.None;
            EndNode ??= NodeData.None;
        }

        /// <summary>
        /// Проверяет все блоки: не null и значения корректны. Ошибки — <see cref="VertArmDesignException"/>
        /// со списком по всем блокам.
        /// </summary>
        private void Validate() => PalkaRules.ThrowIfAny(Errors());

        /// <summary>
        /// Ошибки всех блоков списком, без исключения (для чтения из палки).
        /// </summary>
        internal List<string> Errors()
        {
            var errors = new List<string>();
            Check(errors, nameof(VertArm), VertArm, b => b.Errors());
            Check(errors, nameof(VertArmDop), VertArmDop, b => b.Errors());
            Check(errors, nameof(VertArmTortsa), VertArmTortsa, b => b.Errors());
            Check(errors, nameof(GorArm), GorArm, b => b.Errors());
            Check(errors, nameof(GorPka), GorPka, b => b.Errors());
            Check(errors, nameof(VertPka), VertPka, b => b.Errors());
            Check(errors, nameof(Shpilka), Shpilka, b => b.Errors());

            // Узлы проверяются вместе с армированием, из которого берутся диаметры.
            if (VertArmTortsa != null && GorArm != null)
            {
                CheckNode(errors, nameof(StartNode), PalkaRules.StartEnd, StartNode);
                CheckNode(errors, nameof(EndNode), PalkaRules.EndEnd, EndNode);
            }

            return errors;
        }

        private void CheckNode(List<string> errors, string name, string end, NodeData node)
        {
            if (node == null)
                errors.Add($"{name}: узел не задан (null). Если узла нет — NodeData.None.");
            else
                errors.AddRange(PalkaRules.Node(end, node.VertArmTortsa, node.GorPka, node.Type, VertArmTortsa.DiameterStart, GorArm.Diameter));
        }

        private static void Check<T>(List<string> errors, string name, T block, Func<T, List<string>> blockErrors) where T : class
        {
            if (block == null)
                errors.Add($"{name}: блок не задан (null). Если армирования нет — {name}Data.None.");
            else
                errors.AddRange(blockErrors(block));
        }

        /// <summary>
        /// Вертикальное армирование (ВертАрм).
        /// Row2Diameter = 0 — симметричное.
        /// Диаметры и шаг — параметры палки, остальное — ES.
        /// </summary>
        [DataContract]
        public sealed class VertArmData
        {
            public VertArmData() { }

            /// <param name="diameter">
            /// ВертАрм_Диаметр, мм. 0 — ВертАрм нет.
            /// </param>
            /// <param name="row2Diameter">
            /// ВертАрм_2ряд_Диаметр, мм. 0 — симметричное армирование.
            /// </param>
            /// <param name="step">
            /// ВертАрм_Шаг, мм.
            /// </param>
            [SetsRequiredMembers]
            public VertArmData(int diameter, int row2Diameter, int step)
            {
                Diameter = diameter;
                Row2Diameter = row2Diameter;
                Step = step;
            }

            /// <summary>
            /// Симметричное армирование
            /// </summary>
            /// <param name="diameter">
            /// ВертАрм_Диаметр, мм. 0 — ВертАрм нет.
            /// </param>
            /// <param name="step">
            /// ВертАрм_Шаг, мм.
            /// </param>
            [SetsRequiredMembers]
            public VertArmData(int diameter, int step) : this(diameter, 0, step) { }

            /// <summary>
            /// ВертАрм нет.
            /// </summary>
            public static VertArmData None => new VertArmData(0, 0, 0);

            // ---------- Параметры палки ----------

            /// <summary>
            /// ВертАрм_Диаметр, мм.
            /// </summary>
            [PalkaParam("ВертАрм_Диаметр")]
            public required int Diameter { get; init; }

            /// <summary>
            /// ВертАрм_2ряд_Диаметр, мм. 0 — симметричное армирование.
            /// </summary>
            [PalkaParam("ВертАрм_2ряд_Диаметр")]
            public required int Row2Diameter { get; init; }

            /// <summary>
            /// ВертАрм_Шаг, мм.
            /// </summary>
            [PalkaParam("ВертАрм_Шаг")]
            public required int Step { get; init; }

            /// <summary>
            /// ВертАрм.Вкл: вычисляется, диаметр > 0.
            /// </summary>
            [PalkaParam("ВертАрм.Вкл")]
            internal bool Enabled => !IsNone;

            // ---------- ES ----------

            ///// <summary>
            ///// Кратность стержней. Стержни умеют увеличивать длину, чтобы стали кратными принятым длинам.
            ///// </summary>
            //[DataMember(Name = "lengthMultiple", Order = 0)]
            //public bool LengthMultiple { get; init; } = false;

            /// <summary>
            /// Отступ от грани снизу, мм. Используется над проемом.
            /// </summary>
            [DataMember(Name = "offsetFromBottom", Order = 1)]
            public int OffsetFromBottom { get; init; } = 0;

            /// <summary>
            /// Настройки 1 ряда.
            /// Обязательны, если ВертАрм есть; без ВертАрм — не задаются.
            /// </summary>
            [DataMember(Name = "row1", Order = 2, EmitDefaultValue = false)]
            public RowData Row1 { get; init; }

            /// <summary>
            /// Настройки 2 ряда.
            /// Обязательны при несимметричном армировании; при симметричном — не задаются.
            /// </summary>
            [DataMember(Name = "row2", Order = 3, EmitDefaultValue = false)]
            public RowData Row2 { get; init; }

            /// <summary>
            /// ВертАрм нет: диаметр 0.
            /// </summary>
            public bool IsNone => Diameter == 0;

            /// <summary>
            /// Симметричное армирование: 2 ряд не задан (ВертАрм_2ряд_Диаметр = 0).
            /// </summary>
            public bool Symmetrical => Row2Diameter == 0;

            internal List<string> Errors()
            {
                var errors = PalkaRules.VertArm(Diameter, Row2Diameter, Step);

                if (IsNone)
                {
                    errors.AddRange(PalkaRules.RowNotExpected("VertArm.Row1", Row1 != null, "ВертАрм нет (ВертАрм_Диаметр = 0)"));
                    errors.AddRange(PalkaRules.RowNotExpected("VertArm.Row2", Row2 != null, "ВертАрм нет (ВертАрм_Диаметр = 0)"));
                    return errors;
                }

                errors.AddRange(PalkaRules.NotNegative("VertArm.OffsetFromBottom", OffsetFromBottom));

                if (Row1 == null)
                    errors.Add($"VertArm.Row1: не задан, а ВертАрм есть (ВертАрм_Диаметр = {Diameter}).");
                else
                    errors.AddRange(Row1.Errors("VertArm.Row1"));

                if (Symmetrical)
                    errors.AddRange(PalkaRules.RowNotExpected("VertArm.Row2", Row2 != null, "армирование симметричное (ВертАрм_2ряд_Диаметр = 0)"));
                else if (Row2 == null)
                    errors.Add($"VertArm.Row2: не задан, а армирование несимметричное (ВертАрм_2ряд_Диаметр = {Row2Diameter}).");
                else
                    errors.AddRange(Row2.Errors("VertArm.Row2"));

                return errors;
            }

            /// <summary>
            /// Ряд ВертАрм. Хранится в ES.
            /// </summary>
            [DataContract]
            public sealed class RowData
            {
                /// <summary>
                /// Форма: «1», «101_Г», «206_Г».
                /// </summary>
                [DataMember(Name = "form", Order = 0)]
                public string Form { get; init; } = DesignValues.Form1;

                /// <summary>
                /// Формировать выпуск. Для формы «101_Г» выпуск невозможен.
                /// </summary>
                [DataMember(Name = "starterBars", Order = 1)]
                public bool StarterBars { get; init; }

                private int _starterLength;
                private int _offsetFromTopOfSlab;
                private string _anchorSide = DesignValues.AnchorLeft;

                /// <summary>
                /// Длина выпуска, мм. Учитывается только при StarterBars = true.
                /// </summary>
                public int StarterLength { get => _starterLength; init => _starterLength = value; }

                /// <summary>
                /// Отступ от верха плиты, мм. Учитывается только при StarterBars = false.
                /// </summary>
                public int OffsetFromTopOfSlab { get => _offsetFromTopOfSlab; init => _offsetFromTopOfSlab = value; }

                /// <summary>
                /// Сторона анкеровки: «Влево», «Вправо». Учитывается только для формы «101_Г».
                /// </summary>
                public string AnchorSide { get => _anchorSide; init => _anchorSide = value; }

                // В JSON пишется только то, что учитывается: длина выпуска — при выпуске,
                // отступ от плиты — без выпуска, сторона анкеровки — для 101_Г.

                [DataMember(Name = "starterLength", Order = 2, EmitDefaultValue = false)]
                private int? StarterLengthJson
                {
                    get => StarterBars ? _starterLength : (int?)null;
                    set => _starterLength = value ?? 0;
                }

                [DataMember(Name = "offsetFromTopOfSlab", Order = 3, EmitDefaultValue = false)]
                private int? OffsetFromTopOfSlabJson
                {
                    get => StarterBars ? (int?)null : _offsetFromTopOfSlab;
                    set => _offsetFromTopOfSlab = value ?? 0;
                }

                [DataMember(Name = "anchorSide", Order = 4, EmitDefaultValue = false)]
                private string AnchorSideJson
                {
                    get => Form == DesignValues.Form101G ? _anchorSide : null;
                    set => _anchorSide = value ?? DesignValues.AnchorLeft;
                }

                [OnDeserializing]
                private void OnDeserializing(StreamingContext _) => _anchorSide = DesignValues.AnchorLeft;

                internal List<string> Errors(string name) =>
                    PalkaRules.VertArmRow(name, Form, AnchorSide, StarterBars, StarterLength, OffsetFromTopOfSlab);
            }
        }

        /// <summary>
        /// Дополнительное вертикальное армирование (ВертАрм_Доп).
        /// Диаметры — параметры палки (кроме TortsaDiameterEnd), остальное — ES.
        /// </summary>
        [DataContract]
        public sealed class VertArmDopData
        {
            public VertArmDopData() { }

            /// <param name="diameter">
            /// ВертАрм_Доп_Диаметр, мм. 0 — нет.
            /// </param>
            /// <param name="row2Diameter">
            /// ВертАрм_Доп_2ряд_Диаметр, мм. 0 — нет.
            /// </param>
            /// <param name="tortsaDiameter">
            /// ВертАрмТорца_Доп_Диаметр, мм. 0 — нет.
            /// </param>
            [SetsRequiredMembers]
            public VertArmDopData(int diameter, int row2Diameter, int tortsaDiameter)
            {
                Diameter = diameter;
                Row2Diameter = row2Diameter;
                TortsaDiameterStart = tortsaDiameter;
            }

            /// <summary>
            /// Симметричное армирование: 2 ряд равен 1 ряду, Symmetrical = true.
            /// </summary>
            /// <param name="diameter">
            /// ВертАрм_Доп_Диаметр и ВертАрм_Доп_2ряд_Диаметр, мм.
            /// </param>
            /// <param name="tortsaDiameter">
            /// ВертАрмТорца_Доп_Диаметр, мм. 0 — нет.
            /// </param>
            public static VertArmDopData Symmetric(int diameter, int tortsaDiameter = 0) =>
                new VertArmDopData(diameter, diameter, tortsaDiameter) { Symmetrical = true };

            /// <summary>
            /// Доп. армирования нет.
            /// </summary>
            public static VertArmDopData None => new VertArmDopData(0, 0, 0);

            // ---------- Параметры палки ----------

            /// <summary>
            /// ВертАрм_Доп_Диаметр, мм.
            /// </summary>
            [PalkaParam("ВертАрм_Доп_Диаметр")]
            public required int Diameter { get; init; }

            /// <summary>
            /// ВертАрм_Доп_2ряд_Диаметр, мм.
            /// </summary>
            [PalkaParam("ВертАрм_Доп_2ряд_Диаметр")]
            public required int Row2Diameter { get; init; }

            /// <summary>
            /// ВертАрмТорца_Доп_Диаметр, мм.
            /// </summary>
            [PalkaParam("ВертАрмТорца_Доп_Диаметр")]
            public required int TortsaDiameterStart { get; init; }

            // ---------- ES ----------

            /// <summary>
            /// ВертАрмТорца_Доп_Диаметр в конце, мм. Пока только хранится в ES.
            /// </summary>
            [DataMember(Name = "tortsaDiameterEnd", Order = 0)]
            public required int TortsaDiameterEnd { get; init; }

            ///// <summary>
            ///// Кратность стержней.
            ///// </summary>
            //[DataMember(Name = "lengthMultiple", Order = 1)]
            //public bool LengthMultiple { get; init; }

            /// <summary>
            /// Симметричное доп. армирование: задаётся 1 рядом, 2 ряд — 0 или такой же, как 1.
            /// </summary>
            [DataMember(Name = "symmetrical", Order = 2)]
            public bool Symmetrical { get; init; }

            /// <summary>
            /// Анкеровка, мм. В основную стену.
            /// </summary>
            [DataMember(Name = "anchorage", Order = 3)]
            public int Anchorage { get; init; }

            /// <summary>
            /// Настройки 1 ряда.
            /// Обязательны, если ВертАрм_Доп_Диаметр > 0; иначе не задаются.
            /// </summary>
            [DataMember(Name = "row1", Order = 4, EmitDefaultValue = false)]
            public RowData Row1 { get; init; }

            /// <summary>
            /// Настройки 2 ряда.
            /// Обязательны, если ВертАрм_Доп_2ряд_Диаметр > 0; иначе не задаются.
            /// </summary>
            [DataMember(Name = "row2", Order = 5, EmitDefaultValue = false)]
            public RowData Row2 { get; init; }

            // ---------- Вычисляемые ----------

            /// <summary>
            /// Доп. армирования нет.
            /// </summary>
            public bool IsNone => Diameter == 0 && Row2Diameter == 0;

            internal List<string> Errors()
            {
                var errors = PalkaRules.VertArmDop(Diameter, Row2Diameter, TortsaDiameterStart);

                CheckRow(errors, "VertArmDop.Row1", Row1, "ВертАрм_Доп_Диаметр", Diameter);
                CheckRow(errors, "VertArmDop.Row2", Row2, "ВертАрм_Доп_2ряд_Диаметр", Row2Diameter);
                if (!IsNone)
                    errors.AddRange(PalkaRules.NotNegative("VertArmDop.Anchorage", Anchorage));

                // Сравнение рядов — только когда оба нужных ряда заданы (иначе ошибка уже есть выше).
                if (Row2Diameter <= 0 || (Row1 != null && Row2 != null))
                    errors.AddRange(PalkaRules.DopSymmetry("VertArmDop", Symmetrical, Diameter, Row2Diameter,
                        Row1?.Form, Row2?.Form, Row1?.StarterLength ?? 0, Row2?.StarterLength ?? 0));
                return errors;
            }

            /// <summary>
            /// Ряд обязателен при диаметре > 0 и не задаётся при диаметре 0.
            /// </summary>
            private static void CheckRow(List<string> errors, string name, RowData row, string diameterName, int diameter)
            {
                if (diameter > 0)
                {
                    if (row == null)
                        errors.Add($"{name}: не задан, а ряд есть ({diameterName} = {diameter}).");
                    else
                        errors.AddRange(row.Errors(name));
                }
                else
                {
                    errors.AddRange(PalkaRules.RowNotExpected(name, row != null, $"ряда нет ({diameterName} = 0)"));
                }
            }

            /// <summary>
            /// Ряд доп. армирования. Хранится в ES.
            /// </summary>
            [DataContract]
            public sealed class RowData
            {
                /// <summary>
                /// Форма: «1», «206_Г».
                /// </summary>
                [DataMember(Name = "form", Order = 0)]
                public string Form { get; init; } = DesignValues.Form1;

                /// <summary>
                /// Длина выпуска, мм.
                /// </summary>
                [DataMember(Name = "starterLength", Order = 1)]
                public int StarterLength { get; init; }

                internal List<string> Errors(string name) => PalkaRules.DopRow(name, Form, StarterLength);
            }
        }

        /// <summary>
        /// Армирование торца (ВертАрмТорца).
        /// </summary>
        public sealed class VertArmTortsaData
        {
            public VertArmTortsaData() { }

            /// <param name="diameter">
            /// ВертАрмТорца_Диаметр, мм. 0 — нет.
            /// </param>
            /// <param name="step">
            /// ВертАрмТорца_Шаг, мм.
            /// </param>
            /// <param name="offset">
            /// ВертАрмТорца_Отступ, мм.
            /// </param>
            /// <param name="countInRow">
            /// ВертАрмТорца_КоличВРяду.
            /// </param>
            /// <param name="countPerEdge">
            /// ВертАрмТорца_КоличНаТорец.
            /// </param>
            [SetsRequiredMembers]
            public VertArmTortsaData(int diameter, int step, int offset, int countInRow, int countPerEdge)
            {
                DiameterStart = diameter;
                Step = step;
                Offset = offset;
                CountInRow = countInRow;
                CountPerEdge = countPerEdge;
            }

            /// <summary>
            /// Типовое армирование торца:
            /// 2 в ряду, 4 на торец.
            /// </summary>
            /// <param name="diameter">
            /// ВертАрмТорца_Диаметр, мм. 0 — нет.
            /// </param>
            /// <param name="step">
            /// ВертАрмТорца_Шаг, мм.
            /// </param>
            /// <param name="offset">
            /// ВертАрмТорца_Отступ, мм.
            /// </param>
            [SetsRequiredMembers]
            public VertArmTortsaData(int diameter, int step, int offset)
                : this(diameter, step, offset, 2, 4) { }

            /// <summary>
            /// Армирования торца нет.
            /// </summary>
            public static VertArmTortsaData None => new VertArmTortsaData(0, 0, 0, 0, 0);

            /// <summary>
            /// ВертАрмТорца_Диаметр, мм.
            /// </summary>
            [PalkaParam("ВертАрмТорца_Диаметр")]
            public required int DiameterStart { get; init; }

            /// <summary>
            /// ВертАрмТорца_Диаметр, мм.
            /// </summary>
            public required int DiameterEnd { get; init; }

            /// <summary>
            /// ВертАрмТорца_Шаг, мм.
            /// </summary>
            [PalkaParam("ВертАрмТорца_Шаг")]
            public required int Step { get; init; }

            /// <summary>
            /// ВертАрмТорца_Отступ от Торца до центра арматуры, мм.
            /// </summary>
            [PalkaParam("ВертАрмТорца_Отступ")]
            public required int Offset { get; init; }

            /// <summary>
            /// ВертАрмТорца_КоличВРяду.
            /// </summary>
            /// <remarks>
            /// Вдоль толщины (поперек стены) от 2 до 3-ех(при необходимости усиления)
            /// </remarks>
            [PalkaParam("ВертАрмТорца_КоличВРяду")]
            public required int CountInRow { get; init; }

            /// <summary>
            /// ВертАрмТорца_КоличНаТорец.
            /// </summary>
            /// <remarks>
            /// Суммарное количество стержней в торце
            /// </remarks>
            [PalkaParam("ВертАрмТорца_КоличНаТорец")]
            public required int CountPerEdge { get; init; }

            /// <summary>
            /// Армирования торца нет: оба диаметра 0.
            /// </summary>
            public bool IsNone => DiameterStart == 0;

            internal List<string> Errors() => PalkaRules.VertArmTortsa(DiameterStart, Step, Offset, CountInRow, CountPerEdge);
        }

        /// <summary>
        /// Горизонтальное армирование (ГорАрм).
        /// </summary>
        public sealed class GorArmData
        {
            public GorArmData() { }

            /// <param name="diameter">
            /// ГорАрм_Диаметр, мм. 0 — ГорАрм нет.
            /// </param>
            /// <param name="step">
            /// ГорАрм_Шаг, мм.
            /// </param>
            /// <param name="offset">
            /// ГорАрм_Отступ — снизу и сверху, мм.
            /// </param>
            /// <param name="offsetFromEdge">
            /// ГорАрм_ОтступОтТорца, мм.
            /// </param>
            /// <param name="inTopDrop">
            /// ГорАрм_ПерепадСверху.Вкл.
            /// </param>
            /// <param name="bottomZone">
            /// Нижняя зона учащения. Нет — <see cref="ZoneData.None"/>.
            /// </param>
            /// <param name="topZone">
            /// Верхняя зона учащения. Нет — <see cref="ZoneData.None"/>.
            /// </param>
            [SetsRequiredMembers]
            public GorArmData(int diameter, int step, int offset, int offsetFromEdge, bool inTopDrop, ZoneData bottomZone, ZoneData topZone)
            {
                Diameter = diameter;
                Step = step;
                OffsetBottom = offset;
                OffsetFromEdge = offsetFromEdge;
                InTopDrop = inTopDrop;
                BottomZone = bottomZone;
                TopZone = topZone;
            }

            /// <summary>
            /// Без зон учащения и армирования в перепаде
            /// </summary>
            /// <param name="diameter">
            /// ГорАрм_Диаметр, мм. 0 — ГорАрм нет.
            /// </param>
            /// <param name="step">
            /// ГорАрм_Шаг, мм.
            /// </param>
            /// <param name="offset">
            /// ГорАрм_Отступ — снизу и сверху, мм.
            /// </param>
            /// <param name="offsetFromEdge">
            /// ГорАрм_ОтступОтТорца, мм.
            /// </param>
            [SetsRequiredMembers]
            public GorArmData(int diameter, int step, int offset, int offsetFromEdge) : this(diameter, step, offset, offsetFromEdge, false, ZoneData.None, ZoneData.None) { }

            /// <summary>
            /// ГорАрм нет.
            /// </summary>
            public static GorArmData None => new GorArmData(0, 0, 0, 0, false, ZoneData.None, ZoneData.None);

            /// <summary>
            /// ГорАрм_Диаметр, мм.
            /// </summary>
            [PalkaParam("ГорАрм_Диаметр")]
            public required int Diameter { get; init; }

            /// <summary>
            /// ГорАрм_Шаг, мм.
            /// </summary>
            [PalkaParam("ГорАрм_Шаг")]
            public required int Step { get; init; }

            /// <summary>
            /// ГорАрм_Отступ — снизу, мм.
            /// </summary>
            [PalkaParam("ГорАрм_Отступ")]
            public required int OffsetBottom { get; init; }

            /// <summary>
            /// ГорАрм_Отступ — сверху, мм.
            /// </summary>
            public required int OffsetUp { get; init; }

            /// <summary>
            /// ГорАрм_ОтступОтТорца, мм.
            /// </summary>
            /// <remarks>
            /// Принимаем всегда 30мм
            /// </remarks>
            [PalkaParam("ГорАрм_ОтступОтТорца")]
            public required int OffsetFromEdge { get; init; }

            /// <summary>
            /// ГорАрм_ПерепадСверху.Вкл.
            /// </summary>
            /// <remarks>
            /// Уведомление о необходимсоти проверки, когда сверху есть перепад, а так всегда = false
            /// </remarks>
            [PalkaParam("ГорАрм_ПерепадСверху.Вкл")]
            public required bool InTopDrop { get; init; }

            /// <summary>
            /// Нижняя зона учащения.
            /// </summary>
            /// <remarks>
            /// Превуалирует над основным армирование (если не создано как None, то основное армирование начинается после нее)
            /// </remarks>
            [ZoneParams("ГорАрм_ДопШагСнизу", "OLP_ГорАрм_Нижняя зона учащения")]
            public required ZoneData BottomZone { get; init; }

            /// <summary>
            /// Верхняя зона учащения.
            /// </summary>
            [ZoneParams("ГорАрм_ДопШагСверху", "OLP_ГорАрм_Верхняя зона учащения")]
            public required ZoneData TopZone { get; init; }

            /// <summary>
            /// ГорАрм нет: диаметр 0.
            /// </summary>
            public bool IsNone => Diameter == 0;

            /// <summary>
            /// ГорАрм.Вкл: вычисляется, диаметр > 0.
            /// </summary>
            [PalkaParam("ГорАрм.Вкл")]
            internal bool Enabled => !IsNone;

            internal List<string> Errors()
            {
                var errors = PalkaRules.GorArm(Diameter, Step, OffsetBottom, OffsetFromEdge);

                if (BottomZone == null)
                    errors.Add("BottomZone: не задана (null). Если зоны нет — ZoneData.None.");
                else
                    errors.AddRange(PalkaRules.Zone("Нижняя зона учащения ГорАрм", BottomZone.Length, BottomZone.Step, Diameter));

                if (TopZone == null)
                    errors.Add("TopZone: не задана (null). Если зоны нет — ZoneData.None.");
                else
                    errors.AddRange(PalkaRules.Zone("Верхняя зона учащения ГорАрм", TopZone.Length, TopZone.Step, Diameter));

                return errors;
            }

            /// <summary>
            /// Зона учащения ГорАрм.
            /// </summary>
            public sealed class ZoneData
            {
                /// <param name="length">
                /// OLP_ГорАрм_Нижняя/Верхняя зона учащения, мм. 0 — зоны нет.
                /// </param>
                /// <param name="step">
                /// ГорАрм_ДопШагСнизу/Сверху, мм.
                /// </param>
                [SetsRequiredMembers]
                public ZoneData(int length, int step)
                {
                    Length = length;
                    Step = step;
                }

                /// <summary>
                /// Зоны нет.
                /// </summary>
                public static ZoneData None => new ZoneData(0, 0);

                /// <summary>
                /// Длина зоны (по высоте), мм.
                /// </summary>
                [PalkaParam("{length}")]
                public required int Length { get; init; }

                /// <summary>
                /// Шаг в зоне, мм.
                /// </summary>
                [PalkaParam("{step}")]
                public required int Step { get; init; }

                /// <summary>
                /// Зоны нет: длина 0.
                /// </summary>
                public bool IsNone => Length == 0;

                /// <summary>
                /// ГорАрм_ДопШагСнизу/Сверху.Вкл: вычисляется, длина > 0.
                /// </summary>
                [PalkaParam("{step}.Вкл")]
                internal bool Enabled => !IsNone;
            }
        }

        /// <summary>
        /// Горизонтальный П-стержень (ГорПка) - в торцах.
        /// Пока пустой: диаметр берётся из ГорАрм, наличие в узле — <see cref="NodeData.GorPka"/>.
        /// </summary>
        public sealed class GorPkaData
        {
            public GorPkaData() { }

            /// <summary>
            /// ГорПка нет. У пилона — всегда.
            /// </summary>
            public static GorPkaData None => new GorPkaData { IsNone = true };

            // TODO ГорПка_Диаметр: пока не задаётся, в палку пишется диаметр ГорАрм.
            ///// <summary>
            ///// ГорПка_Диаметр, мм.
            ///// </summary>
            //public required int Diameter { get; init; }

            /// <summary>
            /// ГорПка нет. Задаётся в <see cref="None"/>.
            /// </summary>
            public bool IsNone { get; init; }

            internal List<string> Errors() => new List<string>();
        }

        /// <summary>
        /// Узел в конце линии палки.
        /// Узел есть, если в нём есть ВертАрмТорца или ГорПка.
        /// </summary>
        public sealed class NodeData
        {
            public NodeData() { }

            /// <param name="vertArmTortsa">
            /// ВертАрмТорца_Начало/Конец.Вкл.
            /// </param>
            /// <param name="gorPka">
            /// ГорПка_Начало/Конец.Вкл. У пилона — false.
            /// </param>
            /// <param name="type">
            /// Тип узла: «Торец», «Г-узел», «Т-узел», «ГТС». У пилона — «Торец». Хранится в ES.
            /// </param>
            [SetsRequiredMembers]
            public NodeData(bool vertArmTortsa, bool gorPka, string type)
            {
                VertArmTortsa = vertArmTortsa;
                GorPka = gorPka;
                Type = type;
            }

            /// <summary>
            /// Узел пилона: только ВертАрмТорца, тип «Торец».
            /// </summary>
            /// <param name="vertArmTortsa">
            /// ВертАрмТорца_Начало/Конец.Вкл.
            /// </param>
            public static NodeData Pilon(bool vertArmTortsa) => new NodeData(vertArmTortsa, false, DesignValues.NodeTorets);

            /// <summary>
            /// Узла нет.
            /// </summary>
            public static NodeData None => new NodeData(false, false, DesignValues.NodeTorets);

            /// <summary>
            /// ВертАрмТорца_Начало/Конец.Вкл.
            /// </summary>
            [PalkaParam("ВертАрмТорца_{end}.Вкл")]
            public required bool VertArmTortsa { get; init; }

            /// <summary>
            /// ГорПка_Начало/Конец.Вкл.
            /// </summary>
            ///<remarks>
            /// Для рядовых зон - отключаем
            ///</remarks>
            [PalkaParam("ГорПка_{end}.Вкл", WallOnly = true)]
            public required bool GorPka { get; init; }

            /// <summary>
            /// Тип узла. Хранится в ES.
            /// </summary>
            public required string Type { get; init; }

            /// <summary>
            /// Узла нет: ни ВертАрмТорца, ни ГорПка.
            /// </summary>
            public bool IsNone => !VertArmTortsa && !GorPka;
        }

        /// <summary>
        ///  Обрамление вертикальных стержней П-ой или Вертикальный хомут(без верт. стержней) (ВертПка).
        /// </summary>
        /// <remarks>
        /// участки над проемами / плитами
        /// </remarks>
        public sealed class VertPkaData
        {
            public VertPkaData() { }

            /// <param name="diameter">
            /// ВертПка_Диаметр, мм. 0 — ВертПка нет.
            /// </param>
            /// <param name="step">
            /// Шаг ВертПка, мм. Хранится в ES, в палке параметра нет.
            /// </param>
            [SetsRequiredMembers]
            public VertPkaData(int diameter, int step)
            {
                Diameter = diameter;
                Step = step;
            }

            /// <summary>
            /// ВертПка нет.
            /// </summary>
            public static VertPkaData None => new VertPkaData(0, 0);

            /// <summary>
            /// ВертПка_Диаметр, мм.
            /// </summary>
            [PalkaParam("ВертПка_Диаметр")]
            public required int Diameter { get; init; }

            /// <summary>
            /// Шаг ВертПка, мм. Хранится в ES, в палке параметра нет.
            /// </summary>
            public required int Step { get; init; }

            /// <summary>
            /// ВертПка нет: диаметр 0.
            /// </summary>
            public bool IsNone => Diameter == 0;

            /// <summary>
            /// ВертПка.Вкл: вычисляется, диаметр > 0.
            /// </summary>
            [PalkaParam("ВертПка.Вкл")]
            internal bool Enabled => !IsNone;

            internal List<string> Errors() => PalkaRules.VertPka(Diameter, Step);
        }

        /// <summary>
        /// Шпильки.
        /// </summary>
        public sealed class ShpilkaData
        {
            public ShpilkaData() { }

            /// <param name="diameter">
            /// Шпилька_Диаметр, мм. 0 — шпилек нет.
            /// </param>
            [SetsRequiredMembers]
            public ShpilkaData(int diameter) => Diameter = diameter;

            /// <summary>
            /// Шпилек нет.
            /// </summary>
            public static ShpilkaData None => new ShpilkaData(0);

            /// <summary>
            /// Шпилька_Диаметр, мм.
            /// </summary>
            /// <remarks>
            /// По умолчанию 8
            /// </remarks>
            [PalkaParam("Шпилька_Диаметр")]
            public required int Diameter { get; init; }

            /// <summary>
            /// Шпилек нет: диаметр 0.
            /// </summary>
            public bool IsNone => Diameter == 0;

            /// <summary>
            /// Шпилька.Вкл: вычисляется, диаметр > 0.
            /// </summary>
            [PalkaParam("Шпилька.Вкл")]
            internal bool Enabled => !IsNone;

            internal List<string> Errors() => PalkaRules.Diameter("Шпилька_Диаметр", Diameter);
        }
    }
}
