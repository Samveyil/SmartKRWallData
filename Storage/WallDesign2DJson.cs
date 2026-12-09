using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using SmartKRWallData.Data;

// Не зависит от Revit API. Newtonsoft не используем: Revit и надстройки делят одну его копию на процесс,
// и разные версии приводят к FileLoadException.

namespace SmartKRWallData.Storage
{
    public static class WallDesign2DJson
    {
        // Создание сериализатора дорогое (строит контракт по типам) — один экземпляр на всё время работы.
        private static readonly DataContractJsonSerializer Serializer = new DataContractJsonSerializer(
            typeof(WallDesign2D),
            new DataContractJsonSerializerSettings { EmitTypeInformation = EmitTypeInformation.Never });

        /// <summary>
        /// JSON с отступами. Поля из параметров палки ([PalkaParam]) в него не попадают.
        /// </summary>
        public static string ToJson(WallDesign2D design)
        {
            if (design == null)
                throw new ArgumentNullException(nameof(design));

            using (var stream = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, false, true, "  "))
                {
                    Serializer.WriteObject(writer, design);
                }

                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        /// <summary>
        /// Читает JSON без проверки значений: параметры палки и оформление в нём отсутствуют,
        /// их дочитывает хранилище. Отсутствующий блок — None. Неверный JSON — <see cref="FormatException"/>.
        /// </summary>
        public static WallDesign2D FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new FormatException("Пустые данные стены.");

            try
            {
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    return (WallDesign2D)Serializer.ReadObject(stream)
                        ?? throw new FormatException("Пустые данные стены.");
                }
            }
            catch (SerializationException ex)
            {
                throw new FormatException($"Неверный формат данных стены: {ex.Message}", ex);
            }
        }
    }
}
