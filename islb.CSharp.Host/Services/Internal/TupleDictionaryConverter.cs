using Microsoft.FSharp.Reflection;
using Newtonsoft.Json;
using System.Globalization;
using System.Reflection;

namespace islb.CSharp.Host.Services.Internal
{
    public class TupleDictionaryConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType.IsGenericType &&
                   objectType.GetGenericTypeDefinition() == typeof(Dictionary<,>) &&
                   IsTupleType(objectType.GetGenericArguments()[0]);
        }

        public override bool CanWrite => false;

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            var keyType = objectType.GetGenericArguments()[0];
            var valueType = objectType.GetGenericArguments()[1];

            var dictionary = Activator.CreateInstance(objectType);

            if (reader.TokenType == JsonToken.StartObject)
            {
                reader.Read();
                while (reader.TokenType != JsonToken.EndObject)
                {
                    var key = (string)reader.Value;
                    reader.Read();
                    var value = serializer.Deserialize(reader, valueType);

                    var tupleKey = ConvertKeyToTuple(key, keyType);

                    objectType.GetMethod("Add").Invoke(dictionary, new[] { tupleKey, value });

                    reader.Read();
                }
            }

            return dictionary;
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            throw new NotImplementedException();
        }

        private object ConvertKeyToTuple(string keyString, Type tupleType)
        {
            var trimmedKey = keyString.Trim('(', ')');
            var parts = trimmedKey.Split(", ", StringSplitOptions.RemoveEmptyEntries);

            var itemTypes = tupleType.GetGenericArguments();
            if (parts.Length != itemTypes.Length)
                throw new JsonSerializationException($"Expected {itemTypes.Length} items, but found {parts.Length} in key: {keyString}");

            var items = parts.Select((p, i) => ParseValue(p.Trim(), itemTypes[i])).ToArray();

            return CreateTuple(itemTypes, items);
        }

        private static object ParseValue(string value, Type targetType)
        {
            if (targetType.IsEnum)
            {
                return Enum.Parse(targetType, value, true);
            }

            if (IsDiscriminatedUnion(targetType))
            {
                return ParseDiscriminatedUnion(value, targetType);
            }

            if (targetType == typeof(int))
            {
                return int.Parse(value, CultureInfo.InvariantCulture);
            }
            if (targetType == typeof(double))
            {
                value = value.Replace(',', '.');
                return double.Parse(value, CultureInfo.InvariantCulture);
            }
            if (targetType == typeof(float))
            {
                value = value.Replace(',', '.');
                return float.Parse(value, CultureInfo.InvariantCulture);
            }
            if (targetType == typeof(decimal))
            {
                value = value.Replace(',', '.');
                return decimal.Parse(value, CultureInfo.InvariantCulture);
            }
            if (targetType == typeof(bool))
            {
                return bool.Parse(value);
            }

            return Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
        }

        private static bool IsDiscriminatedUnion(Type type)
        {
            return FSharpType.IsUnion(type, BindingFlags.Public | BindingFlags.Static);
        }

        private static object ParseDiscriminatedUnion(string value, Type unionType)
        {
            var unionCases = FSharpType.GetUnionCases(unionType, BindingFlags.Public | BindingFlags.Static);

            foreach (var caseInfo in unionCases)
            {
                if (caseInfo.Name.Equals(value, StringComparison.OrdinalIgnoreCase))
                {
                    var caseValue = FSharpValue.MakeUnion(caseInfo, null, BindingFlags.Public | BindingFlags.Static);
                    return caseValue;
                }
            }

            throw new ArgumentException($"Invalid value for {unionType.Name}: {value}");
        }

        private bool IsTupleType(Type type)
        {
            return type.IsGenericType &&
                   type.FullName.StartsWith("System.Tuple", StringComparison.Ordinal);
        }

        private object CreateTuple(Type[] itemTypes, object[] items)
        {
            var tupleType = Type.GetType($"System.Tuple`{items.Length}");
            var genericTupleType = tupleType.MakeGenericType(itemTypes);

            return Activator.CreateInstance(genericTupleType, items);
        }
    }
}