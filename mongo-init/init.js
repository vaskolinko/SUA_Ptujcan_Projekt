function ustvariBazo(baza, geslo) {
  db.getSiblingDB(baza).createUser({
    user: baza,
    pwd: geslo,
    roles: [{ role: "readWrite", db: baza }]
  });
  print(`Ustvarjena baza in uporabnik: ${baza}`);
}

ustvariBazo("metrike", process.env.METRIKE_DB_GESLO);
ustvariBazo("opozorila", process.env.OPOZORILA_DB_GESLO);
ustvariBazo("slike", process.env.SLIKE_DB_GESLO);
ustvariBazo("iskanje", process.env.ISKANJE_DB_GESLO);