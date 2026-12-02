using Metrike;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

var mongoUrl = new MongoUrl(builder.Configuration.GetConnectionString("Mongo"));
var baza = new MongoClient(mongoUrl).GetDatabase(mongoUrl.DatabaseName);
var racunalniki = baza.GetCollection<Racunalnik>("racunalniki");
var meritve = baza.GetCollection<Meritev>("meritve");

var opozorila = new HttpClient { BaseAddress = new Uri(builder.Configuration["OpozorilaUrl"] ?? "http://localhost:5102") };

//indeks za iskanje meritev
await meritve.Indexes.CreateOneAsync(new CreateIndexModel<Meritev>(Builders<Meritev>.IndexKeys.Ascending(m => m.RacunalnikId)));

var app = builder.Build();
app.MapOpenApi();


// ===== GET =====

app.MapGet("/racunalniki", async () =>
    await racunalniki.Find(_ => true).ToListAsync());

app.MapGet("/racunalniki/{id}", async (string id) =>
    await racunalniki.Find(r => r.Id == id).FirstOrDefaultAsync());

app.MapGet("/meritve", async (string racunalnik) =>
    await meritve.Find(m => m.RacunalnikId == racunalnik).SortByDescending(m => m.Cas).Limit(100).ToListAsync());


// ===== POST =====

app.MapPost("/racunalniki", async (NovRacunalnik zahteva) =>
{
    var racunalnik = new Racunalnik { Ime = zahteva.Ime, IntervalSekunde = zahteva.IntervalSekunde ?? 10 };
    await racunalniki.InsertOneAsync(racunalnik);
    return racunalnik;
});

app.MapPost("/meritve", async (NovaMeritev zahteva) =>
{
    var meritev = new Meritev { RacunalnikId = zahteva.RacunalnikId, Cpu = zahteva.Cpu, Ram = zahteva.Ram, Disk = zahteva.Disk };
    await meritve.InsertOneAsync(meritev);

    // obvestimo Opozorila; če ne delujejo, se meritev vseeno shrani
    try { await opozorila.PostAsJsonAsync("/opozorila/preveri", zahteva); }
    catch { }

    return meritev;
});


// ===== PUT =====

app.MapPut("/racunalniki/{id}", async (string id, PosodobiRacunalnik zahteva) =>
    await racunalniki.UpdateOneAsync(r => r.Id == id, Builders<Racunalnik>.Update.Set(r => r.Ime, zahteva.Ime)));

app.MapPut("/racunalniki/{id}/nastavitve", async (string id, Nastavitve zahteva) =>
    await racunalniki.UpdateOneAsync(r => r.Id == id, Builders<Racunalnik>.Update.Set(r => r.IntervalSekunde, zahteva.IntervalSekunde)));


// ===== DELETE =====

app.MapDelete("/racunalniki/{id}", async (string id) =>
{
    await racunalniki.DeleteOneAsync(r => r.Id == id);
    await meritve.DeleteManyAsync(m => m.RacunalnikId == id);
});

app.MapDelete("/meritve", async (DateTime starejseOd) =>
    await meritve.DeleteManyAsync(m => m.Cas < starejseOd));

app.Run();