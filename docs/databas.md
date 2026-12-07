# Sätta upp databasen

Så här uppdaterar du din lokala databas när schemat i `Database/script.sql` ändras, fyller den med testdata från `Database/seed.sql` och sätter upp testdatabasen `simple_auctions_test` för manuella tester i Postman.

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

## 2. Testdatabasen `simple_auctions_test` (för Postman)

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

## Felsökning

| Fel | Orsak | Lösning |
| --- | --- | --- |
| Nya kolumner saknas, men inget fel visades | Tabellerna fanns redan och `IF NOT EXISTS` hoppade över dem | Släpp databasen och kör skriptet igen |
| `You are not allowed to create a user with GRANT` | Fel host i GRANT. MySQL 8 skapar inte användare via GRANT | Kontrollera hosten (avsnitt 2, steg 3) |
| 500 i Postman och `Access denied for user 'auctionuser'... to database 'simple_auctions_test'` i terminalen | `auctionuser` saknar behörighet till testdatabasen | Kör GRANT (avsnitt 2, steg 4) |
| `The file is locked by: "SimpleAuctions (…)"` vid `dotnet run` | En annan instans av API:et körs redan | Stoppa den andra instansen |
| 500 vid registrering eller när en auktion skapas | Koden skriver ännu inte till de nya obligatoriska kolumnerna | Förväntat tills koden är uppdaterad |
| `Duplicate entry '1' for key '...PRIMARY'` när seed körs | Seed har redan körts i databasen | Släpp databasen, kör `script.sql` och sedan `seed.sql` |
| `No database selected` när seed körs | `seed.sql` har ingen `USE`-rad | Kör `USE simple_auctions_test;` (eller välj databasen i SQL-klienten) först |
| 401 vid inloggning med en användare som fanns förut | Användaren försvann när databasen släpptes | Logga in med en seed-användare, t.ex. `seller@example.test` |
| Tider en timme fel | `NOW()` ger serverns lokala tid, men tiderna lagras i UTC | Använd `UTC_TIMESTAMP(6)` i SQL |
