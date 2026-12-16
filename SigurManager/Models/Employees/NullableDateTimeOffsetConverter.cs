using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SigurManager.Models.Employees
{
    internal sealed class NullableDateTimeOffsetConverter : JsonConverter<DateTimeOffset?>
    {
        private static readonly string[] Formats =
        [
            "yyyy-MM-dd",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd HH:mm:ss.FFFFFFF",
            "dd.MM.yyyy",
            "dd.MM.yyyy HH:mm",
            "dd.MM.yyyy HH:mm:ss"
        ];

        public override bool HandleNull => true;

        public override DateTimeOffset? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return null;
            if (reader.TokenType != JsonTokenType.String)
                throw new JsonException("Ожидалась строка с датой или null.");
            if (reader.TryGetDateTimeOffset(out DateTimeOffset isoDate))
                return isoDate;

            string? text = reader.GetString()?.Trim();
            if (string.IsNullOrEmpty(text))
                return null;
            if (DateTimeOffset.TryParseExact(text, Formats, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeLocal, out DateTimeOffset date))
                return date;

            throw new JsonException("Сервер вернул дату в неподдерживаемом формате.");
        }

        public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options)
        {
            if (value is DateTimeOffset date)
                writer.WriteStringValue(date);
            else
                writer.WriteNullValue();
        }
    }
}
