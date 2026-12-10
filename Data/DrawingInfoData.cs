using SmartKRWallData.Common;

namespace SmartKRWallData.Data
{
    /// <summary>
    /// Оформление: идентификация палки и комплект.
    /// </summary>
    public sealed class DrawingInfoData
    {
        /// <param name="mark">
        /// ADSK_Марка изделия — номер палки.
        /// </param>
        /// <param name="drawingSet">
        /// ADSK_Комплект чертежей.
        /// </param>
        /// <param name="floor">
        /// OLP_Этаж, например -1.
        /// </param>
        /// <param name="section">
        /// OLP_Номер секции. Можно не задавать.
        /// </param>
        /// <param name="building">
        /// ADSK_Номер здания. Можно не задавать.
        /// </param>
        public DrawingInfoData(string drawingSet, double floor, string mark, string section = "", string building = "")
        {
            DrawingSet = drawingSet ?? "";
            Floor = floor;
            Mark = mark ?? "";
            Section = section ?? "";
            Building = building ?? "";
        }

        /// <summary>
        /// ADSK_Комплект чертежей.
        /// </summary>
        [PalkaParam("ADSK_Комплект чертежей", Guid = "e1b06433-f527-403c-8986-af9a01e6be7f")]
        public string DrawingSet { get; private set; }

        /// <summary>
        /// OLP_Этаж.
        /// </summary>
        [PalkaParam("OLP_Этаж", Guid = "f59036bb-fa3d-40a8-bcf6-f6bbc54f26b6")]
        public double Floor { get; private set; }

        /// <summary>
        /// ADSK_Марка изделия.
        /// </summary>
        [PalkaParam("ADSK_Марка изделия", Guid = "92ae0425-031b-40a9-8904-023f7389963b")]
        public string Mark { get; private set; }

        /// <summary>
        /// OLP_Номер секции.
        /// </summary>
        [PalkaParam("OLP_Номер секции")]
        public string Section { get; private set; }

        /// <summary>
        /// ADSK_Номер здания.
        /// </summary>
        [PalkaParam("ADSK_Номер здания")]
        public string Building { get; private set; }
    }
}
