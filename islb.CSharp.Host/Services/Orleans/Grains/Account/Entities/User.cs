using MongoDB.Bson.Serialization.Attributes;

namespace islb.CSharp.Host.Services.Orleans.Grains.Account.Entities;

public sealed class User
{
    [BsonId] public Guid Id { get; set; }

    [BsonElement("username")] public string Username { get; set; }

    [BsonElement("passwordHash")] public string PasswordHash { get; set; }
}