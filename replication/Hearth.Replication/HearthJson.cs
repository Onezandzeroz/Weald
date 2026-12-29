using System.Text;
using System.Text.Json;

namespace Hearth.Replication;

/// <summary>Small helpers for writing JSON without allocating a DOM.</summary>
internal static class HearthJson
{
    public static string WriteObject(Action<Utf8JsonWriter> body)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            body(writer);
            writer.WriteEndObject();
            writer.Flush();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }
}
