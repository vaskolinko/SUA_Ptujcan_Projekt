# PC Nadzorna plošča

Namizna nadzorna plošča, zgrajena iz mikrostoritev: spremljanje CPU, RAM in diska, opozorila po pravilih ter iskanje slik po opisu z AI modelom CLIP.

## Arhitektura

- **Agent** (C#, teče na Windowsu) vsakih nekaj sekund pošlje meritve računalnika.
- **API Gateway** (nginx) je en vhod za vse storitve.
- **4 mikrostoritve**, vsaka z lastno bazo v MongoDB, Dockerfileom in OpenAPI dokumentacijo.

| Storitev | Ogrodje | Port | Pot prek gatewaya | OpenAPI |
| --- | --- | --- | --- | --- |
| Metrike | ASP.NET Core | 5101 | `/api/metrike/` | `/openapi/v1.json` |
| Opozorila | Express (Node.js) | 5102 | `/api/opozorila/` | `/openapi.yaml` |
| Slike | ASP.NET Core | 5103 | `/api/slike/` | `/openapi/v1.json` |
| Iskanje slik | FastAPI (Python) | 5104 | `/api/iskanje/` | `/openapi.json` |

Povezave med storitvami:
- Metrike → Opozorila: vsaka nova meritev se preveri glede na pravila.
- Opozorila → Metrike: ime računalnika za besedilo opozorila.
- Slike → Iskanje slik: nova slika dobi vektor za iskanje.
- Iskanje slik → Slike: prenos slike in podatki najdenih slik.

## Zagon

1. Kopiraj `.env.example` v `.env` in nastavi gesla ter pot do mape s slikami (`SLIKE_MAPA`, s poševnicami naprej, npr. `C:/Users/ime/Pictures`).
2. Zaženi vse storitve:
   ```
   docker compose up -d --build
   ```
   Ob prvem zagonu storitev Iskanje slik prenese AI modela (okrog 1 GB), kar traja nekaj minut.
3. Zaženi agenta:
   ```
   dotnet run --project agent
   ```

Gateway je dostopen na `http://localhost:8080`, npr. `http://localhost:8080/api/metrike/racunalniki`.

## Primeri

```powershell
# novo pravilo za opozorila
Invoke-RestMethod -Method Post -Uri http://localhost:8080/api/opozorila/pravila -ContentType "application/json" -Body '{"ime":"Visok CPU","metrika":"cpu","prag":90}'

# dodaj mapo s slikami in jo preišči
Invoke-RestMethod -Method Post -Uri http://localhost:8080/api/slike/mape -ContentType "application/json" -Body '{"pot":"."}'

# iskanje slik po opisu
Invoke-RestMethod "http://localhost:8080/api/iskanje/iskanje?opis=code%20editor&top=5"
```

Iskanje slik ima tudi vmesnik za preizkušanje na `http://localhost:5104/docs`.

## Struktura

```
├── docker-compose.yml
├── mongo-init/init.js     # ustvari baze in uporabnike
├── gateway/nginx.conf
├── agent/                 # konzolna aplikacija za Windows
└── services/
    ├── metrike/
    ├── opozorila/
    ├── slike/
    └── iskanje/
```