using System.Text.Json;

namespace Invokable.Trigger.Configuration;

/// <summary>Provides the shared JSON serializer settings of the trigger configuration exchange.</summary>
/// <remarks>The DSL serializes the trigger options with these options and the factory deserializes them with the same settings.</remarks>
public static class TriggerJsonOptions
{
    /// <summary>Gets the shared JSON serializer options: web defaults with camelCase property names.</summary>
    public static JsonSerializerOptions SerializerOptions { get; } = new(JsonSerializerDefaults.Web);
}
