using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace EditNET.Helpers
{
    public static class ObjectExtensions
    {
        public static T SerializedCopy<T>(this T original, JsonTypeInfo<T> typeInfo)
        {
            string serialized = JsonSerializer.Serialize(original, typeInfo);
            return JsonSerializer.Deserialize(serialized, typeInfo)!;
        }
    }
}