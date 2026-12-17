# Sätta upp databasen

Så här uppdaterar du din lokala databas när schemat i `Database/script.sql` ändras, fyller den med testdata från `Database/seed.sql` sätter upp testdatabasen `simple_auctions_test` för manuella tester i Postman och kör integrationstesterna mot den.

Anvisningarna fungerar med valfri SQL-klient (DataGrip, Rider, MySQL Workbench) eller med `mysql` i terminalen. Kör alltid som **root** (eller ett annat konto som får skapa databaser).

## Varför databasen måste släppas

Skriptet använder `CREATE TABLE IF NOT EXISTS`. Finns tabellen redan hoppar MySQL över den, **utan att lägga till nya kolumner och utan att visa något fel**. Därför måste databasen släppas och skapas om när schemat ändras. All lokal data i databasen försvinner.

## 1. Utvecklingsdatabasen `simple_auctions`

1. Släpp den gamla databasen:
   ```sql
   DROP DATABASE simple_auctions;
   ```
2. Kör hela `Database/script.sql`. Kopiera innehållet till en konsol och kör allt, eller öppna filen direkt i SQL-klienten.
3. Kontrollera att det finns fyra tabeller:
   ```sql
   SHOW TABLES FROM simple_auctions;
   ```
   Förväntat: `auctions`, `bids`, `categories`, `users`.
4. Kontrollera att de nya kolumnerna finns:
   ```sql
   SHOW COLUMNS FROM simple_auctions.users;
   SHOW COLUMNS FROM simple_auctions.auctions;
   ```

Behörigheten för `auctionuser` finns kvar efter `DROP DATABASE`, eftersom MySQL sparar den separat. Den behöver inte ges igen.

## 2. Testdatabasen `simple_auctions_test` (för Postman och integrationstester)

Med en egen testdatabas påverkar Postman-testerna inte utvecklingsdatabasen, och den kan rensas när som helst.

1. Släpp den gamla testdatabasen om den finns:
   ```sql
   DROP DATABASE IF EXISTS simple_auctions_test;
   ```
2. Kopiera `Database/script.sql` till konsolen och **ändra bara i konsolen**, inte i filen. Byt de två första SQL-raderna till:
   ```sql
   CREATE DATABASE IF NOT EXISTS simple_auctions_test CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
   USE simple_auctions_test;
   ```
   Kör sedan allt.
3. Ta reda på vilken host din `auctionuser` har:
   ```sql
   SELECT user, host FROM mysql.user WHERE user = 'auctionuser';
   ```
4. Ge `auctionuser` samma behörighet som i utvecklingsdatabasen. Byt `'%'` mot den host du fick i steg 3:
   ```sql
   GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions_test.* TO 'auctionuser'@'%';
   ```
   Det här behövs bara första gången testdatabasen skapas.

## 3. Fyll databasen med testdata (`Database/seed.sql`)

Kör seed efter `script.sql`, mot en **tom** databas. Filen har ingen `USE`-rad, så välj databasen först:

```sql
USE simple_auctions_test;
```

Kör sedan hela `Database/seed.sql`. I terminalen: `mysql -u root simple_auctions_test < Database/seed.sql`.

Kontrollera:
```sql
SELECT COUNT(*) FROM categories;  -- 5
SELECT COUNT(*) FROM users;       -- 4
SELECT COUNT(*) FROM auctions;    -- 7
SELECT COUNT(*) FROM bids;        -- 9
```

**Testanvändare** (alla har lösenordet `DemoPassword123!`):

| Id | E-post | Användarnamn | Roll |
| --- | --- | --- | --- |
| 1 | `seller@example.test` | `seller` | Säljare för alla auktioner |
| 2 | `buyer@example.test` | `buyer` | Köpare |
| 3 | `buyer2@example.test` | `buyer2` | Köpare |
| 4 | `admin@example.test` | `admin` | Admin (`is_admin = TRUE`) |

**Auktioner:**

| Id | Namn | Status | Bud | Användbar för |
| --- | --- | --- | --- | --- |
| 1 | Jacket | Pågående | buyer 100, buyer2 110, buyer 120 | Mina bud: buyer leder, flera bud på samma auktion |
| 2 | Headphones | Ej påbörjad | – | Bud på ej påbörjad auktion (B2) |
| 3 | Urn | Avslutad | buyer 50, buyer2 60, buyer 70 | buyer vann (V1, V2) |
| 4 | Christmas tree | Avslutad | buyer 25, buyer2 35 | Startpris och första bud exakt 25 kr, buyer vann inte |
| 5 | Watch | Avbruten | buyer 300 | Ingen vinnare trots bud (V4) |
| 6 | Deck chair | Avslutad | – | Ingen vinnare utan bud (V3) |
| 7 | Book | Pågående | – | Första budet mot startpriset (B5) |

Tiderna är relativa till när seed körs (`UTC_TIMESTAMP(6)`), så statusen stämmer alltid. Kör om seed (efter att databasen släppts och skapats om) om du vill nollställa testdatan.

**Nya testanvändare:** lösenord kan inte skrivas i klartext i SQL, eftersom API:et jämför mot en hash. Skapa hashen med:
```
dotnet run Database/hash-password.cs -- "lösenord"
```
och klistra in den i `seed.sql`.

## 4. Starta API:et mot testdatabasen

Stoppa först API:et om det redan körs (Rider, Visual Studio eller en annan terminal). Annars är porten upptagen och bygget misslyckas.

Miljövariabeln gäller bara i terminalfönstret där den sätts. Stäng fönstret så används `simple_auctions` igen. Ändra lösenordet om ditt `auctionuser` har ett annat.

**Windows (PowerShell):**
```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__AuctionDatabase = "Server=localhost;Port=3306;Database=simple_auctions_test;User ID=auctionuser;Password=kurslosenord"
dotnet run --project src/SimpleAuctions
```

**macOS och Linux (zsh/bash):**
```bash
export ASPNETCORE_ENVIRONMENT=Development
export ConnectionStrings__AuctionDatabase="Server=localhost;Port=3306;Database=simple_auctions_test;User ID=auctionuser;Password=kurslosenord"
dotnet run --project src/SimpleAuctions
```

Vänta på `Now listening on: http://localhost:5050`. Kör sedan en registrering i Postman och kontrollera att användaren hamnar i `simple_auctions_test.users` och inte i `simple_auctions.users`.

## 5. Kör integrationstesterna mot testdatabasen

Integrationstesterna i `tests/SimpleAuctions.IntegrationTests` återställer testdatabasen med `TestDatabase.Reset()` innan de körs. Alla tabeller töms och `Database/seed.sql` läggs in igen, så att testerna alltid börjar från samma data.

- **Det du har lagt in själv i `simple_auctions_test`, till exempel via Postman, försvinner när testerna körs.** Kör testerna först och Postman efteråt, eller räkna med att bara seed-datan finns kvar.
- **Stoppa API:et först.** `dotnet test` bygger om API-projektet och kan inte skriva över `SimpleAuctions.exe` medan API:et körs.
- Testerna läser anslutningen **bara** från miljövariabeln `ConnectionStrings__AuctionDatabase`, aldrig från user-secrets. Saknas den stoppas testerna med ett meddelande.
- Återställningen stoppas om databasens namn inte slutar på `_test`, så att `simple_auctions` aldrig töms av misstag. I CI (`CI=true`) är databasen en engångscontainer och får alltid återställas.

**Windows (PowerShell):**
```powershell
$env:ConnectionStrings__AuctionDatabase = "Server=localhost;Port=3306;Database=simple_auctions_test;User ID=auctionuser;Password=kurslosenord"
dotnet test tests/SimpleAuctions.IntegrationTests
```

**macOS och Linux (zsh/bash):**
```bash
export ConnectionStrings__AuctionDatabase="Server=localhost;Port=3306;Database=simple_auctions_test;User ID=auctionuser;Password=kurslosenord"
dotnet test tests/SimpleAuctions.IntegrationTests
```

Varje test återställer databasen **innan** det körs, inte efter. Efter körningen innehåller `simple_auctions_test` därför seed-datan (5 kategorier, 4 användare, auktion 1–7 och 9 bud) **plus det som det sist körda testet har lagt in**, till exempel auktionen "Umbrella" med starttid 2030-01-01. Nya rader får id efter de tidigare, eftersom `DELETE` inte nollställer AUTO_INCREMENT.

## 6. Produktionsdatabasen (`user11`)

Produktionen använder skolans molndatabas `user11`. Kim har satt upp deployen. Det här är det som rör databasen.

- **Schemat skapas av jobbet `migrate`** i `deploy.yml`. Det kör `Database/script.sql` utan raderna `CREATE DATABASE` och `USE`, eftersom databasen redan finns och heter `user11`.
- **Molndatabasen använder port 3366**, inte standardporten 3306. Ändra inte porten till 3306 vid felsökning.
- **Kategorierna läggs in med `Database/categories.sql`** av jobbet `migrate`, efter schemat och inte med seed (#66). Filen använder `INSERT IGNORE`, så den tål att köras vid varje deploy (L90).
- **Kör aldrig `Database/seed.sql` i produktion.** Den skapar testanvändare och en admin med det kända lösenordet `DemoPassword123!`.
- **Det finns ingen admin från seed.** En admin skapas genom att registrera ett konto med `POST /api/users` och sedan köra `UPDATE users SET is_admin = TRUE WHERE username = '…';` i MySQL (K26). Utan admin går det inte att testa att avbryta en auktion (U5) mot produktionen.
- **Schemaändringar når inte produktionen av sig själva.** `CREATE TABLE IF NOT EXISTS` hoppar över tabeller som redan finns, så nya kolumner kräver en egen `ALTER TABLE`.
- **Adress, användare och lösenord finns bara som GitHub Secrets** (`PROD_DB_HOST`, `PROD_DB_USER`, `PROD_DB_PASSWORD`). De skrivs aldrig in i repot, i testloggar eller i PR:er.
- **API:et får anslutningen via miljövariabeln `ConnectionStrings__AuctionDatabase`**, som i CI. Deployen pushar imagen `ghcr.io/itisliss/simple-auctions-api` till GHCR, och Render kör den med anslutningen som miljövariabel. När deploy hook-PR:en är mergad startar jobbet `render` den nya imagen automatiskt.
- **Minsta behörighet gäller inte fullt ut i produktionen.** Lokalt har `auctionuser` bara SELECT, INSERT, UPDATE och DELETE. I produktionen kör `migrate` `CREATE TABLE` med användaren i `PROD_DB_USER`, så den användaren behöver mer behörighet. Ett eget konto för API:et med bara de fyra rättigheterna vore säkrare (teknisk skuld).
- **Testerna kan inte tömma produktionsdatabasen.** `TestDatabase.Reset()` stoppar om databasens namn inte slutar på `_test`, utom i CI (`CI=true`). Därför finns produktionsuppgifterna bara i jobbet `migrate`, inte i testjobbet.

## Felsökning

| Fel | Orsak | Lösning |
| --- | --- | --- |
| Nya kolumner saknas, men inget fel visades | Tabellerna fanns redan och `IF NOT EXISTS` hoppade över dem | Släpp databasen och kör skriptet igen |
| `You are not allowed to create a user with GRANT` | Fel host i GRANT. MySQL 8 skapar inte användare via GRANT | Kontrollera hosten (avsnitt 2, steg 3) |
| 500 i Postman och `Access denied for user 'auctionuser'... to database 'simple_auctions_test'` i terminalen | `auctionuser` saknar behörighet till testdatabasen | Kör GRANT (avsnitt 2, steg 4) |
| `The file is locked by: "SimpleAuctions (…)"` vid `dotnet run` eller `dotnet test` (MSB3027) | API:et körs redan och låser `SimpleAuctions.exe` | Stoppa API:et (Ctrl+C i terminalen där det startades) |
| `Sätt miljövariabeln ConnectionStrings__AuctionDatabase …` vid `dotnet test` | Miljövariabeln saknas i terminalfönstret | Sätt den enligt avsnitt 5 |
| `Testerna får bara återställa en testdatabas …` vid `dotnet test` | Miljövariabeln pekar på `simple_auctions` | Peka den på `simple_auctions_test` (avsnitt 5) |
| Postman-data i `simple_auctions_test` är borta | Integrationstesterna har återställt databasen till seed | Förväntat. Kör Postman efter testerna (avsnitt 5) |
| 500 vid registrering eller när en auktion skapas | Koden skriver ännu inte till de nya obligatoriska kolumnerna | Förväntat tills koden är uppdaterad |
| `Duplicate entry '1' for key '...PRIMARY'` när seed körs | Seed har redan körts i databasen | Släpp databasen, kör `script.sql` och sedan `seed.sql` |
| `No database selected` när seed körs | `seed.sql` har ingen `USE`-rad | Kör `USE simple_auctions_test;` (eller välj databasen i SQL-klienten) först |
| 401 vid inloggning med en användare som fanns förut | Användaren försvann när databasen släpptes | Logga in med en seed-användare, t.ex. `seller@example.test` |
| Tider en timme fel | `NOW()` ger serverns lokala tid, men tiderna lagras i UTC | Använd `UTC_TIMESTAMP(6)` i SQL |
