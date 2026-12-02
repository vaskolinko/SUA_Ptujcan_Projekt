import express from "express";
import { MongoClient, ObjectId } from "mongodb";

const PORT = process.env.PORT ?? 5102;
const MONGO_URL = process.env.MONGO_URL ?? "mongodb://opozorila:opozorila_geslo_123@localhost:27017/opozorila?authSource=opozorila";
const METRIKE_URL = process.env.METRIKE_URL ?? "http://localhost:5101";

const client = await MongoClient.connect(MONGO_URL);
const db = client.db();
const pravila = db.collection("pravila");
const opozorila = db.collection("opozorila");

const app = express();
app.use(express.json());


// ===== GET =====

app.get("/pravila", async (req, res) => {
  res.json(await pravila.find().toArray());
});

app.get("/opozorila", async (req, res) => {
  res.json(await opozorila.find().sort({ ustvarjeno: -1 }).limit(100).toArray());
});


// ===== POST =====

app.post("/pravila", async (req, res) => {
  const pravilo = { ...req.body, aktivno: true };
  await pravila.insertOne(pravilo);
  res.status(201).json(pravilo);
});

// kliče ga storitev Metrike ob vsaki novi meritvi
app.post("/opozorila/preveri", async (req, res) => {
  const meritev = req.body;
  const aktivna = await pravila.find({ aktivno: true, $or: [{ racunalnikId: null }, { racunalnikId: meritev.racunalnikId }] }).toArray();
  const prekoracena = aktivna.filter(p => meritev[p.metrika] > p.prag);

  let novih = 0;
  for (const p of prekoracena) {
    // novo opozorilo samo, če za to pravilo še ni nepotrjenega
    if (await opozorila.findOne({ praviloId: p._id, potrjeno: false })) continue;

    // ime računalnika dobimo od storitve Metrike
    const racunalnik = await (await fetch(`${METRIKE_URL}/racunalniki/${meritev.racunalnikId}`)).json();

    await opozorila.insertOne({
      praviloId: p._id,
      sporocilo: `${racunalnik.ime}: ${p.metrika} ${meritev[p.metrika]} % presega ${p.prag} %`,
      ustvarjeno: new Date(),
      potrjeno: false
    });
    novih++;
  }

  res.json({ novih });
});


// ===== PUT =====

app.put("/pravila/:id", async (req, res) => {
  await pravila.updateOne({ _id: new ObjectId(req.params.id) }, { $set: req.body });
  res.json({ _id: req.params.id, ...req.body });
});

app.put("/opozorila/:id/potrjeno", async (req, res) => {
  await opozorila.updateOne({ _id: new ObjectId(req.params.id) }, { $set: { potrjeno: true } });
  res.json({ _id: req.params.id, potrjeno: true });
});


// ===== DELETE =====

app.delete("/pravila/:id", async (req, res) => {
  await pravila.deleteOne({ _id: new ObjectId(req.params.id) });
  res.status(204).end();
});

app.delete("/opozorila/:id", async (req, res) => {
  await opozorila.deleteOne({ _id: new ObjectId(req.params.id) });
  res.status(204).end();
});


app.get("/openapi.yaml", (req, res) => {
  res.sendFile("openapi.yaml", { root: import.meta.dirname });
});

app.listen(PORT, () => console.log(`Opozorila na portu ${PORT}`));