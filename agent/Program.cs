using System.Diagnostics;
using System.Net.Http.Json;

string streznik = args.Length > 0 ? args[0] : "http://localhost:8080/api/metrike";
var http = new HttpClient { BaseAddress = new Uri(streznik.TrimEnd('/') + "/") };

var cpuStevec = new PerformanceCounter("Processor", "% Processor Time", "_Total");
var ramStevec = new PerformanceCounter("Memory", "Available MBytes");
cpuStevec.NextValue(); 


var vsi = await http.GetFromJsonAsync<List<Racunalnik>>("racunalniki");
var racunalnik = vsi!.FirstOrDefault(r => r.Ime == Environment.MachineName);
if (racunalnik is null)
{
    var odgovor = await http.PostAsJsonAsync("racunalniki", new { ime = Environment.MachineName });
    racunalnik = await odgovor.Content.ReadFromJsonAsync<Racunalnik>();
}

Console.WriteLine($"Agent za {racunalnik!.Ime} pošilja meritve na {streznik}");

while (true)
{
    try
    {
        double cpu = Math.Round(cpuStevec.NextValue(), 1);

        double skupajMb = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024.0 / 1024.0;
        double ram = Math.Round((skupajMb - ramStevec.NextValue()) / skupajMb * 100, 1);

        var disk = new DriveInfo("C:\\");
        double zasedenostDiska = Math.Round((double)(disk.TotalSize - disk.AvailableFreeSpace) / disk.TotalSize * 100, 1);

        await http.PostAsJsonAsync("meritve", new { racunalnikId = racunalnik.Id, cpu, ram, disk = zasedenostDiska });
        Console.WriteLine($"{DateTime.Now:HH:mm:ss}  CPU {cpu} %   RAM {ram} %   Disk {zasedenostDiska} %");

        
        racunalnik = await http.GetFromJsonAsync<Racunalnik>($"racunalniki/{racunalnik.Id}") ?? racunalnik;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Napaka: {ex.Message}");
    }

    await Task.Delay(TimeSpan.FromSeconds(racunalnik.IntervalSekunde));
}

record Racunalnik(string Id, string Ime, int IntervalSekunde);