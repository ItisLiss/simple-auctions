# Gruppens Postman-test

`simple-auctions-grupp.postman_collection.json` testar hela flödet i auktions-API:et i en enda körning. Samlingen bygger på Kims, Darias och Lisettes Postman-tester. Varje anrop kontrollerar statuskod och, där det finns, felmeddelande och data.

| Mapp | Vad testas | Regler |
| --- | --- | --- |
| 01 Utan inloggning | Lista, visa och budhistorik ger 200. Inloggad användare, egna auktioner, mina bud, skapa, buda och avbryta ger 401 | U3, U5, U6, U7, B1, E2 |
| 02 Registrering och inloggning | Ny användare, dubbletter av e-post och användarnamn, inloggning | U1, U8, L15–L20 |
| 03 Skapa auktion | Auktionen som resten av flödet använder, och fel i namn, startpris, beskrivning, kategori och tider | A1–A6 |
| 04 Lista, filtrera och sortera | Status, kategori, sortering, ordning och ogiltiga värden | F1–F8 |
| 05 Visa auktion | Seed-auktionerna i varje status, med vinnare och slutpris | S1–S5, V1–V5 |
| 06 Bud | Säljaren, för lågt bud, avslutad auktion, minsta höjning, ledaren budar igen. Sedan buyers mina bud: en rad per auktion med högsta budet, senaste först, och resultaten Leading, Outbid, Won och Lost | B2–B9, U7 |
| 07 Egna auktioner | Säljarens auktioner i alla statusar, filter, användare utan auktioner eller bud | E1–E7, U7 |
| 08 Admin avbryter | 403 för vanlig användare, `isAdmin` vid registrering ger inte admin, sedan 404, 409 och 204, avbruten auktion och bud på den. Mina bud visar den avbrutna auktionen, men inte som vunnen | U4, U5, S5, V4, U7 |

## Importera

1. Öppna Postman och klicka på **Import**.
2. Välj `tests/postman/simple-auctions-grupp.postman_collection.json`.
3. Samlingen heter **Simple Auctions – gruppens helhetstest**. Inget environment behövs, eftersom variablerna ligger i samlingen. Har du ett environment valt, till exempel `Lokal`, fungerar det också, men dess `baseUrl` gäller då före samlingens. Den ska vara `http://localhost:5050`.

## Köra

1. **Återställ testdatabasen till seed.** Seed-tiderna är relativa till när seed kördes, och flera tester förutsätter seed-datan (till exempel auktion 1–7). Det enklaste är att köra integrationstesterna, som återställer databasen (se `docs/databas.md` avsnitt 5), eller att köra `Database/seed.sql` efter att tabellerna tömts.
2. **Starta API:et mot `simple_auctions_test`** på `http://localhost:5050` (se `docs/databas.md` avsnitt 4).
3. Högerklicka på samlingen och välj **Run collection**. Kör alla mappar i ordning. Varje mapp bygger på den förra (inloggning, `auctionId`).

Körs API:et på en annan adress ändras variabeln `baseUrl` i samlingen (fliken **Variables**).

## Bra att veta

- **Samlingen kan köras flera gånger i rad.** Varje körning registrerar en ny användare (`demo` + tidsstämpel) och skapar egna auktioner. Kontrollerna av seed-auktionerna tål att det finns fler auktioner, men databasen behöver återställas om seed kördes för mer än ett dygn sedan. Då har auktion 2 startat och är inte längre `NotStarted`.
- **Testdata blir kvar.** Varje körning lämnar användare, auktioner och bud i testdatabasen. Integrationstesterna rensar bort dem.
- **Lösenordet är seed-lösenordet** `DemoPassword123!`, som redan är offentligt i `seed.sql`. Kör inte samlingen mot produktionen: där finns ingen seed-data, och testerna skulle lämna testdata efter sig.
