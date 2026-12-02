using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Metrike;

// dokument v zbirki "racunalniki"
public class Racunalnik
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Ime { get; set; } = "";
    public int IntervalSekunde { get; set; } = 10;
    public DateTime Ustvarjen { get; set; } = DateTime.UtcNow;
}

// dokument v zbirki "meritve"
public class Meritev
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonRepresentation(BsonType.ObjectId)]
    public string RacunalnikId { get; set; } = "";

    public DateTime Cas { get; set; } = DateTime.UtcNow;
    public double Cpu { get; set; }
    public double Ram { get; set; }
    public double Disk { get; set; }
}

public record NovRacunalnik(string Ime, int? IntervalSekunde);
public record PosodobiRacunalnik(string Ime);
public record Nastavitve(int IntervalSekunde);
public record NovaMeritev(string RacunalnikId, double Cpu, double Ram, double Disk);