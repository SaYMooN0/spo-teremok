using System.Text.Json;

namespace Teremok.SharedCore.work;

public static class WorkJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web);
}
