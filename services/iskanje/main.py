import os
import uuid
from io import BytesIO

import httpx
import numpy as np
from fastapi import FastAPI
from PIL import Image
from pydantic import BaseModel
from pymongo import MongoClient
from sentence_transformers import SentenceTransformer

MONGO_URL = os.getenv("MONGO_URL", "mongodb://iskanje:iskanje_geslo_123@localhost:27017/iskanje?authSource=iskanje")
SLIKE_URL = os.getenv("SLIKE_URL", "http://localhost:5103")

baza = MongoClient(MONGO_URL).get_default_database()
vektorji = baza["vektorji"]
iskanja = baza["iskanja"]
slike_api = httpx.Client(base_url=SLIKE_URL, timeout=10)

# modela se naložita enkrat ob zagonu
model_slike = SentenceTransformer("clip-ViT-B-32")
model_besedilo = SentenceTransformer("sentence-transformers/clip-ViT-B-32-multilingual-v1")

app = FastAPI(title="Iskanje slik", version="1.0.0")


class NovVektor(BaseModel):
    slikaId: str


class Iskanje(BaseModel):
    ime: str
    opis: str

#pretvorba slike v vektor in shranjevanje v bazo
def izracunaj_vektor(slika_id: str):
    
    odgovor = slike_api.get(f"/slike/{slika_id}/datoteka")
    odgovor.raise_for_status()
    slika = Image.open(BytesIO(odgovor.content)).convert("RGB")
    vektor = model_slike.encode(slika, normalize_embeddings=True).tolist()
    vektorji.replace_one({"_id": slika_id}, {"_id": slika_id, "vektor": vektor}, upsert=True)


# ===== GET =====

@app.get("/iskanje")
def isci(opis: str, top: int = 20):
    shranjeni = list(vektorji.find())
    if not shranjeni:
        return []

    # podobnost opisa z vsemi slikami
    poizvedba = model_besedilo.encode(opis, normalize_embeddings=True)
    podobnosti = np.array([v["vektor"] for v in shranjeni]) @ poizvedba
    najboljsi = np.argsort(-podobnosti)[:top]

    
    return [
        {"slika": slike_api.get(f"/slike/{shranjeni[i]['_id']}").json(), "podobnost": float(podobnosti[i])}
        for i in najboljsi
    ]


@app.get("/iskanja")
def shranjena_iskanja():
    return list(iskanja.find())


# ===== POST =====

@app.post("/vektorji", status_code=201)
def dodaj_vektor(zahteva: NovVektor):
    izracunaj_vektor(zahteva.slikaId)
    return {"slikaId": zahteva.slikaId}


@app.post("/iskanja", status_code=201)
def shrani_iskanje(zahteva: Iskanje):
    iskanje = {"_id": str(uuid.uuid4()), "ime": zahteva.ime, "opis": zahteva.opis}
    iskanja.insert_one(iskanje)
    return iskanje


# ===== PUT =====

@app.put("/vektorji/{slika_id}")
def preracunaj_vektor(slika_id: str):
    izracunaj_vektor(slika_id)
    return {"slikaId": slika_id}


@app.put("/iskanja/{id}")
def posodobi_iskanje(id: str, zahteva: Iskanje):
    iskanja.update_one({"_id": id}, {"$set": {"ime": zahteva.ime, "opis": zahteva.opis}})
    return {"_id": id, "ime": zahteva.ime, "opis": zahteva.opis}


# ===== DELETE =====

@app.delete("/vektorji/{slika_id}", status_code=204)
def izbrisi_vektor(slika_id: str):
    vektorji.delete_one({"_id": slika_id})


@app.delete("/iskanja/{id}", status_code=204)
def izbrisi_iskanje(id: str):
    iskanja.delete_one({"_id": id})