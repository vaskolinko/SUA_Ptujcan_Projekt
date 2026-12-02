using MongoDB.Driver;
using Slike;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

var mongoUrl = new MongoUrl(builder.Configuration.GetConnectionString("Mongo"));
var baza = new MongoClient(mongoUrl).GetDatabase(mongoUrl.DatabaseName);
var mape = baza.GetCollection<Mapa>("mape");
var slike = baza.GetCollection<Slika>("slike");

string koren = builder.Configuration["SlikeKoren"] ?? "/slike";
var iskanje = new HttpClient { BaseAddress = new Uri(builder.Configuration["IskanjeUrl"] ?? "http://localhost:5104") };
string[] koncnice = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

// indeks za iskanje slik
await slike.Indexes.CreateOneAsync(new CreateIndexModel<Slika>(Builders<Slika>.IndexKeys.Ascending(s => s.MapaId)));

var app = builder.Build();
app.MapOpenApi();


// ===== GET =====

app.MapGet("/slike", async () =>
    await slike.Find(_ => true).Limit(100).ToListAsync());

app.MapGet("/slike/{id}", async (string id) =>
    await slike.Find(s => s.Id == id).FirstOrDefaultAsync());

// datoteka slike 
app.MapGet("/slike/{id}/datoteka", async (string id) =>
{
    var slika = await slike.Find(s => s.Id == id).FirstAsync();
    string pot = Path.Combine(koren, slika.Pot);
    return Results.File(pot, "image/" + Path.GetExtension(pot).TrimStart('.'));
});

app.MapGet("/mape", async () =>
    await mape.Find(_ => true).ToListAsync());


// ===== POST =====

app.MapPost("/mape", async (NovaMapa zahteva) =>
{
    var mapa = new Mapa { Pot = zahteva.Pot, Ime = zahteva.Ime ?? zahteva.Pot };
    await mape.InsertOneAsync(mapa);
    await PreisciMapo(mapa);
    return mapa;
});

app.MapPost("/mape/{id}/osvezi", async (string id) =>
{
    var mapa = await mape.Find(m => m.Id == id).FirstAsync();
    int novih = await PreisciMapo(mapa);
    return new { novih };
});


// ===== PUT =====

app.MapPut("/slike/{id}", async (string id, PosodobiSliko zahteva) =>
    await slike.UpdateOneAsync(s => s.Id == id,
        Builders<Slika>.Update.Set(s => s.Opis, zahteva.Opis).Set(s => s.Oznake, zahteva.Oznake)));

app.MapPut("/mape/{id}", async (string id, PosodobiMapo zahteva) =>
    await mape.UpdateOneAsync(m => m.Id == id, Builders<Mapa>.Update.Set(m => m.Ime, zahteva.Ime)));


// ===== DELETE =====

// odstrani sliko iz kataloga (datoteka ostane na disku)
app.MapDelete("/slike/{id}", async (string id) =>
{
    await slike.DeleteOneAsync(s => s.Id == id);
    try { await iskanje.DeleteAsync($"/vektorji/{id}"); } catch { }
});

// odstrani mapo in njene slike iz kataloga
app.MapDelete("/mape/{id}", async (string id) =>
{
    var idjiSlik = await slike.Find(s => s.MapaId == id).Project(s => s.Id).ToListAsync();
    await slike.DeleteManyAsync(s => s.MapaId == id);
    await mape.DeleteOneAsync(m => m.Id == id);

    try
    {
        foreach (var slikaId in idjiSlik)
            await iskanje.DeleteAsync($"/vektorji/{slikaId}");
    }
    catch { }
});

app.Run();


// poišče nove slike v mapi, jih shrani in pošlje v Iskanje slik
async Task<int> PreisciMapo(Mapa mapa)
{
    var znane = await slike.Find(s => s.MapaId == mapa.Id).Project(s => s.Pot).ToListAsync();
    var nove = new List<Slika>();

    foreach (string datoteka in Directory.EnumerateFiles(Path.Combine(koren, mapa.Pot), "*", SearchOption.AllDirectories))
    {
        string pot = Path.GetRelativePath(koren, datoteka).Replace('\\', '/');
        if (!koncnice.Contains(Path.GetExtension(datoteka).ToLower()) || znane.Contains(pot))
            continue;

        nove.Add(new Slika { MapaId = mapa.Id!, Pot = pot, Ime = Path.GetFileName(datoteka), Velikost = new FileInfo(datoteka).Length });
    }

    if (nove.Count == 0)
        return 0;

    await slike.InsertManyAsync(nove);

    try
    {
        foreach (var slika in nove)
            await iskanje.PostAsJsonAsync("/vektorji", new { slikaId = slika.Id });
    }
    catch { }

    return nove.Count;
}