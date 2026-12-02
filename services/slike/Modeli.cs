using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Slike;

[BsonIgnoreExtraElements]
public class Mapa
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    public string Pot { get; set; } = "";
    public string Ime { get; set; } = "";
}

[BsonIgnoreExtraElements]
public class Slika
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    [BsonRepresentation(BsonType.ObjectId)]
    public string MapaId { get; set; } = "";
    public string Pot { get; set; } = "";
    public string Ime { get; set; } = "";
    public long Velikost { get; set; }
    public string Opis { get; set; } = "";
    public List<string> Oznake { get; set; } = new();
}

public record NovaMapa(string Pot, string? Ime);
public record PosodobiMapo(string Ime);
public record PosodobiSliko(string Opis, List<string> Oznake);