# Simple Auctions

En liten startpunkt för kursprojektet i **Test, integration, leverans**. C#/.NET 10 Minimal API, MySQL och explicita SQL-frågor med MySqlConnector. Strukturen följer [MovieAPI](https://github.com/no92one/MovieAPI) och kursguiderna om REST och sessionsinloggning.

## Kom igång

Du behöver .NET 10 SDK och MySQL 8.0.16 eller senare (exempelvis MySQL 8.4).

1. Klona repositoryt och gå till projektmappen.
2. Kör `Database/script.sql` i din SQL-klient. Skriptet skapar databas och tabeller utan att radera befintlig data.
3. Skapa ett separat databaskonto. Kör med ett administratörskonto och välj ett eget lösenord:

```sql
CREATE USER 'auctionuser'@'%' IDENTIFIED BY 'byt-till-eget-losenord';
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions.* TO 'auctionuser'@'%';
```

Anpassa host om MySQL körs i exempelvis Docker eller Laragon.

4. Konfigurera lokal anslutning och starta API:et från repots rotmapp:

```bash
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=simple_auctions;User ID=auctionuser;Password=byt-till-eget-losenord;" --project src/SimpleAuctions
dotnet run --project src/SimpleAuctions
```

API:et kör på `http://localhost:5050` med den medföljande utvecklingsprofilen. Vi använder 5050 i stället för 5000 eftersom macOS AirPlay-mottagare upptar port 5000 och då svarar med 403 i stället för API:et. Konfiguration kan också ges med miljövariabeln `ConnectionStrings__AuctionDatabase`. Inga riktiga anslutningsuppgifter ska checkas in.

I Rider eller Visual Studio öppnar du `SimpleAuctions.slnx`.

## Köra testerna

Integrationstesterna och API-testerna behöver testdatabasen `simple_auctions_test` med seed-data. Hur den skapas, fylls och återställs står i [docs/databas.md](docs/databas.md), avsnitt 2–5. Kort version, från repots rotmapp i PowerShell:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__AuctionDatabase = "Server=localhost;Port=3306;Database=simple_auctions_test;User ID=auctionuser;Password=byt-till-eget-losenord"
dotnet test -m:1
```

Samma sak i bash eller zsh (macOS, Linux):

```bash
export ASPNETCORE_ENVIRONMENT=Development
export ConnectionStrings__AuctionDatabase="Server=localhost;Port=3306;Database=simple_auctions_test;User ID=auctionuser;Password=byt-till-eget-losenord"
dotnet test -m:1
```

- **`-m:1`** kör testprojekten ett i taget. De delar samma testdatabas, och integrationstesterna återställer den före varje test.
- **Stoppa API:et först.** På Windows är `SimpleAuctions.exe` annars låst och bygget misslyckas (MSB3027).
- Integrationstesterna får bara återställa en databas vars namn slutar på `_test` (utom i CI), så utvecklings- och produktionsdatabasen kan inte tömmas av misstag.

`global.json` låser .NET SDK till version 10, så att alla och CI bygger med samma version.

### Gruppens Postman-test

Hela flödet kan också köras i Postman med `tests/postman/simple-auctions-grupp.postman_collection.json` (94 anrop, 198 kontroller). Hur den importeras och körs står i [tests/postman/README.md](tests/postman/README.md). Testdatabasen ska ha seed från samma dygn, eftersom seed-tiderna är relativa.

## Docker och driftsättning

### Köra med Docker lokalt

`docker compose` startar API:et och en MySQL-databas med schema och seed-data. Lösenorden ligger i en `.env`-fil som inte checkas in:

```bash
cp .env.example .env    # byt värdena i .env
docker compose up --build
```

API:et svarar på `http://localhost:5050` och databasen på port 3307. Databasimagen (`Database/Dockerfile`) kör `script.sql` och `seed.sql` vid första start.

### Det driftsatta API:et

API:et körs på Render: <https://simple-auctions-api-latest.onrender.com/api/auctions>

- Render kör API-imagen `ghcr.io/itisliss/simple-auctions-api:latest` från GitHub Container Registry.
- Tabellerna ligger i skolans MySQL-databas `user11`. Anslutningen är en miljövariabel i Render och finns inte i repot.
- Produktionen har ingen seed-data, bara schemat och kategorierna. Admin-kontot är skapat för hand (K26).
- Gratisnivån stänger av tjänsten efter 15 minuter utan trafik. Första anropet efter en paus kan ta upp till en minut.

### Pipeline

| Workflow | Körs när | Jobb |
| --- | --- | --- |
| `ci.yml` | PR och push till `dev` och `main` | Bygger, kör alla tester mot MySQL 8.0 med seed och bygger Docker-imagen |
| `deploy.yml` | Push till `main`, eller Run workflow | `test` → `deploy` och `migrate` → `render` |

- **`test`:** samma tester som i CI. Inget går vidare om något test är rött.
- **`deploy`:** bygger API- och databasimagen och pushar dem till GHCR.
- **`migrate`:** kör `script.sql` (utan `CREATE DATABASE` och `USE`) och `categories.sql` mot `user11`.
- **`render`:** anropar Renders deploy hook, så att Render startar den nya imagen.

Uppgifterna till produktionsdatabasen och deploy hooken finns bara som GitHub Secrets. De ligger bara i jobben `migrate` och `render`, aldrig i `test`, eftersom `TestDatabase.Reset()` tillåts när `CI=true`.

## Manuell testning med curl

Spara alltid cookiefiler i mappen `cookies/`. Mappen ignoreras av git, så inloggningssessioner hamnar aldrig i repot. En cookiefil som sparas av någon annanstans skyddas inte.

```bash
mkdir cookies
curl -c cookies/seller.txt -H "Content-Type: application/json" -d '{"email":"seller@example.test","password":"DemoPassword123!"}' http://localhost:5050/api/auth/login
curl -b cookies/seller.txt http://localhost:5050/api/auth/login
```

`-c` sparar cookien vid inloggning och `-b` skickar med den i nästa anrop. I Windows PowerShell skriver du `curl.exe` i stället för `curl`.

## Struktur

| Del | Ansvar |
| --- | --- |
| `SimpleAuctions.slnx` | Solution med API-projektet och testprojekten |
| `src/SimpleAuctions/` | API-projektet |
| `src/SimpleAuctions/Program.cs` | Konfiguration, DI, session och registrering av endpoints |
| `src/SimpleAuctions/Models/` | User, Auction och Bid som records |
| `src/SimpleAuctions/DTOs/` | Data in till API:et och användarsvar utan lösenordshash |
| `src/SimpleAuctions/Endpoints/` | HTTP, session, grundvalidering och svar |
| `src/SimpleAuctions/Repositories/` | Parameteriserad SQL och mappning från MySQL |
| `src/SimpleAuctions/Rules/BidRules.cs` | Budregler som kan testas utan databas |
| `tests/SimpleAuctions.UnitTests/` | Enhetstester av regler och validering, med testdubblar |
| `tests/SimpleAuctions.IntegrationTests/` | Integrationstester mot en separat testdatabas |
| `tests/SimpleAuctions.ApiTests/` | Automatiserade API-tester av anrop, statuskoder och åtkomst |
| `Database/script.sql` | Databas och tre tabeller |
| `docs/` | Auktionsregler och övrig projektdokumentation |

Testprojekten ligger utanför `src/SimpleAuctions/`, eftersom API-projektet tar med alla `.cs`-filer i sina undermappar. Manuell och utforskande API-testning görs med Postman.

En budläggning går från endpoint till BidRepository, som kontrollerar att auktionen finns, anropar `BidRules.Validate(amount)` och sparar budet. Budreglerna är avsiktligt ofullständiga: studenterna ska undersöka och vidareutveckla dem.

## Databas och regler

Schemat finns i `Database/script.sql` och testdatan i `Database/seed.sql`. Allt om databaserna (utveckling, test och produktion) står i [docs/databas.md](docs/databas.md).

| Tabell | Kolumner |
| --- | --- |
| users | id, email (unik), username (unik), password_hash, is_admin |
| categories | id, name |
| auctions | id, name, description, start_price, start_time, end_time, cancelled_at, seller_id, category_id |
| bids | id, amount, time, buyer_id, auction_id |

- Alla regler har ett id (till exempel A1, B6, F7) och står i [docs/auktionsregler.md](docs/auktionsregler.md). Testerna och testloggarna hänvisar till dem.
- Status (`NotStarted`, `Active`, `Ended`, `Cancelled`), aktuellt pris och vinnare lagras inte. De räknas ut från tiderna och buden.
- Alla tider lagras i UTC. Skicka tider som ISO 8601 med `Z` eller explicit offset.
- Säljare och köpare tas från sessionen, och budets tid sätts av servern.
- Seed har fyra användare (`seller`, `buyer`, `buyer2`, `admin`) med lösenordet `DemoPassword123!`. Seed körs bara lokalt och i CI, aldrig i produktion.

## Endpoints

| Metod | URL | Funktion | Inloggning |
| --- | --- | --- | --- |
| POST | /api/users | Registrera användare (U1, U8) | Nej |
| GET | /api/users/{id} | Visa egen användare | Ja |
| POST | /api/auth/login | Logga in med e-post eller användarnamn (U9) | Nej |
| GET | /api/auth/login | Kontrollera inloggning (U6) | Ja |
| DELETE | /api/auth/login | Logga ut (U6) | Nej |
| GET | /api/auctions | Lista auktioner, med `status`, `categoryId`, `sort` och `order` (F1–F8) | Nej |
| GET | /api/auctions/{id} | Visa auktion med status, aktuellt pris, vinnare och bud | Nej |
| POST | /api/auctions | Skapa auktion (A1–A7, U2) | Ja |
| GET | /api/auctions/{id}/bids | Visa budhistoriken, högsta först | Nej |
| POST | /api/auctions/{id}/bids | Lägg bud (B1–B8). Bud kan inte ändras eller tas bort (B9) | Ja |
| GET | /api/users/me/auctions | Egna auktioner i alla statusar, med samma filter som listan (E1–E7) | Ja |
| GET | /api/users/me/bids | Auktioner man har budat på, en gång per auktion med sitt högsta bud, status och resultat (`Leading`, `Outbid`, `Won`, `Lost`), senaste budet först (U7) | Ja |
| POST | /api/auctions/{id}/cancel | Avbryta auktion (U5) | Ja, admin |

Exempel på request bodies:

```json
{ "email": "ny@example.test", "username": "nyanvandare", "password": "DemoPassword123!" }
```

Registrering. Inloggning tar `username` eller `email` och `password`.

```json
{ "name": "Umbrella", "description": "Black umbrella found on tram 2.", "startPrice": 25.00, "endTime": "2030-01-01T12:00:00Z", "categoryId": 5 }
```

Skapa auktion. `startTime` är frivillig och utelämnad startar auktionen direkt (A4).

```json
{ "amount": 110 }
```

Lägg bud.

## Arbetsfördelning och bidrag

Ansvarsområdena står i [docs/testplan.md](docs/testplan.md), avsnitt 6. Alla har utvecklat och testat inom sitt område, loggat i sin egen testlogg i `docs/testlogg/` och granskat varandras PR:er.

### Lisette

- **Databasen:** schemat med kategorier, startpris, starttid och avbrott (`Database/script.sql`), seed med användare, auktioner och bud i alla statusar (`Database/seed.sql`), testdatabasen `simple_auctions_test` och `TestDatabase.Reset()` med skydd mot att tömma andra databaser än `_test`, `Database/categories.sql` för produktionen och [docs/databas.md](docs/databas.md).
- **Auktioner (A1–A6):** validering av namn, beskrivning, startpris, tider och kategori med TDD.
- **Lista, filtrera och sortera (F1–F8):** `AuctionListService` med testdubblar (`FakeAuctionReader`, `FixedTimeProvider`).
- **Egna auktioner (E1–E7):** `GET /api/users/me/auctions`.
- **CI:** MySQL-tjänsten och schemat i CI.
- **Tester:** enhets- och integrationstester, Postman före och efter varje ändring, testtäckning med coverlet (L108) och gruppens Postman-helhetstest i `tests/postman/`. Allt loggat i [docs/testlogg/Lisette-testlogg.md](docs/testlogg/Lisette-testlogg.md).

### Kim

- **Användare och inloggning (U1, U5, U6, U8, U9):** registrering med användarnamn och kantfall för längd och tecken, inloggning med e-post eller användarnamn, utloggning, och admin som avbryter en auktion (404, 409 och 204) med TDD.
- **Åtkomst (U2–U7, E2):** API-tester för vad som kräver inloggning (401), vad som kräver admin (403) och vad som är öppet utan inloggning (U3).
- **API-tester:** `WebApplicationFactory`-tester för registrering, inloggning, åtkomst, admin, skapa auktion (A1–A3, A6) och egna auktioner (E2, E3, E7). Karakteriseringstester visades röda med en tillfällig feländring innan de committades.
- **CI:** första `ci.yml`, testerna mot testdatabasen med `-m:1`, uppdaterade actions, lösenord som GitHub Secrets och MySQL 8.0 som i produktionen.
- **Docker och deploy:** Dockerfile för API:et, databasimage och `docker compose`, `deploy.yml` med `test`, `deploy`, `migrate` och `render`, tabellerna i `user11` och API:et på Render.
- **Tester:** manuella tester i Postman och curl, utforskande tester efter schemaändringar och alla pipelinekörningar. Allt loggat i [docs/testlogg/Kim-testlogg.md](docs/testlogg/Kim-testlogg.md).

### Daria

- **Status (S1–S5):** `AuctionStatusRules.GetStatus`, som räknar ut statusen från starttid, sluttid och avbrott. "Nu" skickas in, så att gränsen exakt vid sluttiden kan testas. TDD.
- **Budregler (B2–B8):** `BidRules` för pågående auktion, säljaren får inte buda, startpris, minsta höjning 10 kr och att ledaren inte får höja sitt eget bud. TDD, och kopplade till API:et i `BidRepository` med 403 och 409.
- **Maxbeloppet (B4):** högst 10 000 000 kr, efter Lisettes fynd i L113. TDD med röd, grön och refaktor.
- **Vinnare och pris (V1–V5):** `WinnerRules` för vinnare, slutpris och `GetCurrentPrice`, som används både i listan och i detaljvyn.
- **Tester:** utforskande tester i Postman av startkoden (D01–D15), enhetstester, API-tester i `BidTests` och regressionstester (D37–D43). Allt loggat i [docs/testlogg/Daria-testlogg.md](docs/testlogg/Daria-testlogg.md).
- **Dokumentation:** [docs/testplan.md](docs/testplan.md).

## Avgränsning

Sessionsinloggningen följer kursens pedagogiska exempel med `HttpContext.Session`. Lösenord hashats med ASP.NET Cores `PasswordHasher`, och hash returneras aldrig till klienten. Sessioner finns i processens minne, försvinner vid omstart och delas inte mellan instanser. Produktionsläge kräver HTTPS för cookien. Produktionsautentisering, sessionsrotation, CSRF-skydd och inloggningsbegränsning behöver behandlas före verklig användning. 

Vidareutveckla startpunkten med testning, dokumentation och små funktionella steg enligt projektuppgiften.
