using islb.CSharp.Host.Services.Internal;
using islb.CSharp.Host.Services.Orleans.Grains;
using islb.CSharp.Host.Services.Orleans.Grains.Account;
using islb.CSharp.Host.Storage;
using Newtonsoft.Json;
using Orleans.Serialization;

namespace islb.CSharp.Host.Services.Orleans;

public static class SerializerBuilderExtension
{
    public static void ConfigureDomainTypesSerializer(this ISerializerBuilder builder)
    {
        var settings = new JsonSerializerSettings();

        settings.Converters.Add(new TupleDictionaryConverter());

        builder.AddNewtonsoftJsonSerializer(
            isSupported: type =>
            {
                if (IsSupportedType(type))
                {
                    return true;
                }

                var message =
                    $"TYPE SERIALIZATION IS NOT SUPPORTED FOR <{type.Name}>. Fix it in {nameof(SerializerBuilderExtension)}";
                Console.WriteLine(message);
                throw new NotSupportedException(message);
            },
            jsonSerializerSettings: settings);
    }

    private const string GRPCNamespace = "islb.CSharp.Host.gRPC";
    private const string DomainNamespace = "Domain";

    private static readonly string[] AuthTypePatterns =
    {
        nameof(AccountState),
        nameof(UserIdentity),
        nameof(RegisterResult),
    };

    private static bool IsAuthMessage(Type type) =>
        AuthTypePatterns.Any(keyword => type.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase));

    private static bool IsDomainNamespace(Type type) =>
        type.Namespace?.Equals(DomainNamespace, StringComparison.OrdinalIgnoreCase) ?? false;

    private static bool IsGRPCMessage(Type type) =>
        type.Namespace?.Equals(GRPCNamespace, StringComparison.OrdinalIgnoreCase) ?? false;

    private static bool IsSupportedType(Type type)
    {
        return IsDomainNamespace(type)
               || IsAuthMessage(type)
               || IsGRPCMessage(type);
    }
}