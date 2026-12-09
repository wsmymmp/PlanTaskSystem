using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PlanTaskSystem.Api.Core.Serialization;

/// <summary>
/// 宽松的日期时间序列化器。
/// 前端（Element Plus 日期选择器）习惯传 "yyyy-MM-dd HH:mm:ss"，而 System.Text.Json 默认只认 ISO 8601，
/// 直接 400 且报错信息是 "The dto field is required"，非常难排查。这里统一兼容常见格式。
/// </summary>
public class FlexibleDateTimeConverter : JsonConverter<DateTime>
{
    private static readonly string[] Formats =
    {
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-ddTHH:mm:ss",
        "yyyy-MM-dd HH:mm",
        "yyyy-MM-ddTHH:mm",
        "yyyy-MM-dd",
        "yyyy/MM/dd HH:mm:ss",
        "yyyy/MM/dd"
    };

    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("时间字段格式不正确");

        var text = reader.GetString();
        if (string.IsNullOrWhiteSpace(text))
            throw new JsonException("时间字段不能为空");

        if (DateTime.TryParseExact(text, Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact))
            return exact;

        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var loose))
            return loose;

        throw new JsonException($"时间格式无法识别：{text}");
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
    }
}
