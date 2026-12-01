# Testlogg – Lisette

Här loggar jag alla tester och kontroller jag kör, både de som går igenom och de som misslyckas. Misslyckade tester analyserar jag: ligger felet i koden, testet, testdatan eller miljön?

**Mina ansvarsområden:** Fas 0 (grundstruktur), auktioner (skapa med kategori, startpris och starttid; lista, sortera, filtrera, egna auktioner), integrationstester av SQL samt testdatabas och seed-data.

**Typ:** Bygge, Manuell, Enhet, Integration, API (automatiserat), Miljö

## Logg

| Id | Datum | Vad testades | Typ | Förväntat | Faktiskt | Resultat | Analys och åtgärd | AI-stöd |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| L01 | 2026-11-27 | Bygga startprojektet med `dotnet build` | Bygge | Bygget lyckas | 0 fel, 0 varningar | ✅ Godkänt | – | Ja |
| L02 | 2026-11-27 | Köra `Database/script.sql` mot MySQL 8.4.3 i Laragon | Miljö | Databasen `simple_auctions` med tabellerna users, auctions och bids skapas | Alla tre tabellerna skapades, övriga databaser orörda | ✅ Godkänt | – | Ja |
| L03 | 2026-11-30 | `GET /api/auctions` i webbläsaren mot lokalt API | Manuell | 200 OK med tom lista `[]` | 500 Internal Server Error | ❌ Underkänt | **Fel i miljön.** Kontot `auctionuser` och user-secrets var korrekt uppsatta, men inloggning direkt i MySQL med lösenordet från user-secrets gav `ERROR 1045 Access denied`. Det fanns ingen anonym användare som kunde ta över inloggningen, så lösenordet i databasen stämde inte med user-secrets. Åtgärd: satte kontots lösenord så att det stämmer med user-secrets. | Ja |
| L04 | 2026-11-30 | Omtest av L03: `GET /api/auctions` | Manuell | 200 OK med `[]` | 200 OK med `[]` | ✅ Godkänt | Bekräftar att åtgärden i L03 löste felet. | Nej |
| L05 | 2026-11-30 | Fas 0: bygga API:et efter flytt till `src/SimpleAuctions/` | Bygge | Bygget lyckas | 0 fel | ✅ Godkänt | Med `global.json` byggs projektet med .NET SDK 10.0.400 i stället för SDK 11, som annars är standard på min dator. | Ja |
| L06 | 2026-11-30 | Fas 0: `dotnet test` för hela solution | Bygge | Alla testprojekt byggs och körningen blir grön | 1 test godkänt (`StartupTests.Get_root_returns_200`). Enhets- och integrationsprojekten saknar tester än. Exit code 0. | ✅ Godkänt | Visar att de tomma testprojekten inte stoppar körningen och att `WebApplicationFactory` fungerar utan ändringar i `Program.cs`. | Ja |
| L07 | 2026-11-30 | Fas 0: starta API:et från ny plats på port 5050 och anropa `GET /api/auctions` | Manuell | 200 OK med `[]` | 500 Internal Server Error | ❌ Underkänt | **Fel i testuppställningen, inte i koden.** API:et startades med `--no-launch-profile`, så miljön sattes inte till Development. User-secrets läses bara in i Development, och därför saknades anslutningssträngen. Samtidigt svarade min andra instans på port 5000, som körde i Development, med 200. | Ja |
| L08 | 2026-11-30 | Omtest av L07 med `ASPNETCORE_ENVIRONMENT=Development` | Manuell | 200 OK med `[]` | 200 OK med `[]` | ✅ Godkänt | Den enda skillnaden mot L07 var miljöinställningen. Flytten till `src/` påverkar inte user-secrets, eftersom `UserSecretsId` är oförändrat. | Ja |
| L09 | 2026-12-01 | Regeln `cookies/` i `.gitignore`: skapade testfilen `cookies/seller.txt` och körde `git status` och `git check-ignore -v cookies/seller.txt` | Manuell | Mappen `cookies/` syns inte i `git status`, och filen ignoreras av regeln `cookies/` | `cookies/` saknades under "Untracked files". `check-ignore` gav `.gitignore:73:cookies/  cookies/seller.txt` | ✅ Godkänt | Ändringen kom från granskning av PR:en (cookiefiler som `buyer.txt` fångades inte). Jag testade en fil, eftersom alla filer i mappen tillhör samma ekvivalensklass. **Begränsning:** en cookiefil som sparas utanför mappen, till exempel `buyer.txt` i rotmappen, ignoreras inte. Därför står det i README att cookiefiler ska sparas i `cookies/`. Testfilen raderades efteråt. | Delvis (vägledning) |
| L10 | 2026-12-01 | `dotnet build` från rotmappen före push | Bygge | Bygget lyckas | Build succeeded | ✅ Godkänt | – | Nej |
| L11 | 2026-12-01 | `dotnet test` från rotmappen före push | Bygge | Alla tester godkända | Total 1, godkända 1, misslyckade 0. Två varningar: "No test is available" för UnitTests och IntegrationTests | ✅ Godkänt | Varningarna är förväntade, eftersom enhets- och integrationsprojekten är tomma efter Fas 0. | Nej |
| L12 | 2026-12-01 | Starta API:et med `dotnet run -- project src/SimpleAuctions` | Manuell | API:et startar | "Couldn't find a project to run" | ❌ Underkänt | **Fel i testuppställningen.** Skrivfel i kommandot: mellanslag i `--project`. Ensamt `--` betyder att resten skickas till programmet, så dotnet letade efter ett projekt i rotmappen, där det inte finns något sedan Fas 0. Rätt kommando: `dotnet run --project src/SimpleAuctions`. | Delvis (vägledning) |
| L13 | 2026-12-01 | Starta API:et och öppna `http://localhost:5050/api/auctions` | Manuell | 200 OK med `[]` | `ERR_CONNECTION_REFUSED`. Terminalen visade `Now listening on: http://localhost:50` | ❌ Underkänt | **Fel i koden (konfiguration).** I commit ab8240f "Byt standardport till 5050" stod `http://localhost:50` i `launchSettings.json`. Raden tappade två siffror när jag delade upp ändringarna i två commits. Upptäcktes före push, så ingen annan påverkades. | Delvis (vägledning) |
| L14 | 2026-12-01 | Omtest av L13 efter rättning av `launchSettings.json` | Manuell | API:et lyssnar på 5050 och `GET /api/auctions` ger 200 OK med `[]` | Terminalen visade `Now listening on: http://localhost:5050`. `GET /api/auctions` gav 200 OK med `[]` | ✅ Godkänt | Bekräftar rättningen. Regressionstest av portändringen. | Delvis (vägledning) |

## Lärdomar

- Ett 500-fel betyder att adressen hittades men att något gick fel i servern. Felet syns i loggen i Rider, i Run-fönstret.
- Två av två fel hittills låg i miljön eller testuppställningen, inte i koden. Det är viktigt att kontrollera miljön innan man drar slutsatsen att koden är fel.
