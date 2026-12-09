# Testlogg – Kim

Här loggar jag alla tester och kontroller jag kör, både de som går igenom och de som misslyckas. Misslyckade tester analyserar jag: ligger felet i koden, testet, testdatan eller miljön? Detaljer (commits, kod och granskning) finns i respektive PR.

**Mina ansvarsområden:** Användare och behörighet (admin-roll, avbryta auktion, auktioner jag budat på, tillåten och nekad åtkomst), automatiserade API-tester samt CI/CD (GitHub Actions, statisk analys, dependency gate, deploy och secrets). Korstestar bud och avslut (Darias del).

**Typ:** Bygge, Manuell, Enhet, Integration, API (automatiserat), Miljö

## Logg

| Id | Datum | Vad testades | Typ | Förväntat | Faktiskt | Resultat | Analys och åtgärd | AI-stöd |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| K01 | 2026-12-01 | Bud på 0 kr som inloggad köpare (Postman) | Manuell | 400, budet sparas inte (B4) | 201, budet sparades | ❌ Underkänt | **Fel i koden.** `BidRules.Validate` kontrollerar bara decimaler, inte att beloppet är större än 0. Åtgärd: B4 med TDD (Daria). | Ja |
| K02 | 2026-12-01 | Bud på -1 kr som inloggad köpare (Postman) | Manuell | 400, budet sparas inte (B4) | 201, budet sparades | ❌ Underkänt | **Fel i koden.** Samma orsak och åtgärd som K01. | Ja |
| K03 | 2026-12-01 | Bud på 10,005 kr som inloggad köpare (Postman) | Manuell | 400, högst två decimaler (B4) | 400, budet sparades inte | ✅ Godkänt | Decimalregeln fungerar. | Ja |
| K04 | 2026-12-01 | Första CI-flödet i GitHub Actions (`ci.yml`) | Bygge | Bygge och tester gröna | Alla steg gröna. [Körning](https://github.com/ItisLiss/simple-auctions/actions/runs/46669318827) | ✅ Godkänt | Bygget fungerar i en ren miljö, inte bara lokalt. Att CI blir rött vid fel visas i K11. | Ja |
| K05 | 2026-12-02 | Utloggning som inloggad köpare: logga in, GET, DELETE, GET (Postman) | Manuell | 200, 200, 204, 401 (U6) | 200, 200, 204, 401 | ✅ Godkänt | Sista GET visar att sessionen faktiskt är borta, inte bara att statuskoden är rätt. | Ja |
| K06 | 2026-12-02 | Utloggning när man redan är utloggad (Postman) | Manuell | 204 (U6) | 204 | ✅ Godkänt | Stämmer med U6. Automatiseras i K07. | Ja |
| K07 | 2026-12-02 | `U6_Logout_when_not_logged_in_returns_204` i `AuthTests.cs` | API (automatiserat) | Grönt. Rött om förväntat ändras till `OK` | Grönt, och rött med `OK` | ✅ Godkänt | Karakteriseringstest av K06. Kontrollen med `OK` visar att testet kan bli rött. | Ja |
| K08 | 2026-12-03 | `Bid_when_not_logged_in_returns_401` i `AccessTests.cs` | API (automatiserat) | 401 | 401, och rött med `Created` | ✅ Godkänt | Karakteriseringstest. Påhittad anslutningssträng behövs, annars ger CI 500 eftersom user-secrets saknas där. | Ja |
| K09 | 2026-12-04 | `Create_auction_when_not_logged_in_returns_401` i `AccessTests.cs` | API (automatiserat) | 401 | 401, och rött med `Created` | ✅ Godkänt | Karakteriseringstest. Giltig body, så att enda orsaken till 401 är att man inte är inloggad. | Ja |
| K10 | 2026-12-04 | Refaktorering: hjälpmetoden `CreateClientWithFakeDatabase()` i `AccessTests.cs` | API (automatiserat) | Samma resultat före och efter | 5 gröna före och efter | ✅ Godkänt | Testerna fungerade som skyddsnät. Anslutningssträngen finns nu på ett ställe. | Ja |
| K11 | 2026-12-04 | Avsiktligt fel: utloggning ger 200 i stället för 204. PR #14, stängd utan merge | Bygge | Testet och CI blir röda | Rött lokalt och i CI. [Körning](https://github.com/ItisLiss/simple-auctions/actions/runs/47334954683/job/145047840887) | ✅ Godkänt | Visar kedjan regel → test → CI: felet stoppas innan det når `dev`. Gav en varning om Node.js 20 (åtgärdas i K15). | Ja |
| K12 | 2026-12-04 | TDD: mina bud utan inloggning ger 401 (U7) | API (automatiserat) | Rött (404) innan endpointen finns, sedan 401 | Rött: 404. Grönt efter endpointen | ✅ Godkänt | Första versionen använde `POST` och var röd av fel anledning. Upptäcktes före commit. Endpointen returnerar tills vidare en tom lista. | Ja |
| K13 | 2026-12-06 | Hämta användare utan inloggning: `GET /api/auth/login` och `GET /api/users/1` | API (automatiserat) | 401 för båda | 401, och rött med `OK` | ✅ Godkänt | Karakteriseringstester. Hela U6 täcks nu av automatiserade tester. | Ja |
| K14 | 2026-12-06 | Mina bud i Postman, utan och med inloggning (U7) | Manuell | 401, sedan 200 med `[]` | 401, sedan 200 med `[]` | ✅ Godkänt | Den tomma listan är förväntad i nuvarande TDD-steg. Nästa steg: visa användarens bud. | Ja |
| K15 | 2026-12-06 | `actions/checkout` v4 → v7 och `actions/setup-dotnet` v4 → v6. PR #18 | Bygge | Grönt, och ingen varning om Node.js 20 | Grönt utan varningar. [Körning](https://github.com/ItisLiss/simple-auctions/actions/runs/47650973309/job/146086713021) | ✅ Godkänt | Underhåll av beroenden. Varningen från K11 är borta. | Ja |
| K16 | 2026-12-07 | Utforskande test efter nytt schema (PR #21): inloggning och registrering (Postman) | Manuell | Inloggning 200, registrering 500 | Inloggning 200, registrering 500 (MySQL-fel om `username`) | ❌ Underkänt | **Fel i koden.** Schemat kräver `username`, men koden sparar det inte. CI märkte inget, eftersom API-testerna inte använde databasen. Åtgärdas i K21. | Ja |
| K17 | 2026-12-07 | TDD: avbryta auktion utan inloggning ger 401 (U5) | API (automatiserat) | Rött (404) innan endpointen finns, sedan 401 | Byggde först inte. Sedan rött (404), sedan grönt | ✅ Godkänt | Ett kompileringsfel är inte ett rött test. En endpoint klipptes ut av misstag. Upptäcktes med `git diff` och återställdes. | Ja |
| K18 | 2026-12-08 | TDD: icke-admin som avbryter auktion får 403 (U4, U5). Första testet mot databasen. PR #23 | API (automatiserat) | Rött (204), sedan 403 lokalt och i CI | Rött: 204. Grönt lokalt och i CI. [Körning](https://github.com/ItisLiss/simple-auctions/actions/runs/48077354020/job/147515745664) | ✅ Godkänt | CI kör nu `seed.sql`. Testet kontrollerar inloggningen först, så att det inte blir rött av fel anledning. Databaslösenordet står i klartext i `ci.yml`. | Ja |
| K19 | 2026-12-09 | `dotnet test -m:1` mot testdatabasen, lokalt och i CI. PR #26 | Bygge | 14 gröna | Röda vid de tre första körningarna, sedan 14 gröna. [Körning](https://github.com/ItisLiss/simple-auctions/actions/runs/48274769949/job/148201556468) | ✅ Godkänt | **Inga fel i koden.** Miljövariabel och lösenord saknades (miljö), och `AdminTests` körde innan databasen var fylld (testdata). Åtgärd: API-testerna ska köra `Reset()` själva. | Ja |
| K20 | 2026-12-09 | TDD: inloggning med användarnamn (U9), plus kantfall. PR #27 | API (automatiserat) | Rött, sedan 200. Kantfall: 200, 200, 401, 401, 400 | Rött: 400. Sedan grönt. [Körning](https://github.com/ItisLiss/simple-auctions/actions/runs/48349806188/job/148466899707) | ✅ Godkänt | Kantfallen är karakteriseringstester. `Buyer` fungerar tack vare databasens kollation, inte koden. Lisettes förslag på felmeddelande togs in. | Ja |
| K21 | 2026-12-09 | TDD: registrering med användarnamn (U1, U8), en regel i taget, plus kantfall. PR #29 | API (automatiserat) | Varje test rött av rätt anledning, sedan grönt | Alla röda, sedan gröna. [Körning](https://github.com/ItisLiss/simple-auctions/actions/runs/48360936772/job/148506974179) | ✅ Godkänt | **Åtgärdar K16.** 51 tecken gav 500 ("Data too long") och stoppas nu i valideringen. Gränsvärden: 3 och 51 avvisas, 4 och 50 godkänns. | Ja |
| K22 | 2026-12-09 | TDD: avbryta auktion som admin, 404 och 409 (U5). PR #30 | API (automatiserat) | Rött (204), sedan 404 och 409 | Rött: 204. Sedan grönt. [Körning](https://github.com/ItisLiss/simple-auctions/actions/runs/48365382205/job/148522844618) | ✅ Godkänt | En SQL-sats gör kontroll och avbrytning, så samtidiga anrop kan inte krocka. Inte testat än: att 204 faktiskt avbryter, eftersom API-testerna inte kör `Reset()`. | Ja |

## Lärdomar

- **Gammal testdata gör resultat svårtolkade.** Gamla bud låg kvar i auktionen, och det gick inte att se vilket bud som kom från vilket test. Därför behövs en testdatabas som kan återställas.
- **Ett lyckat anrop betyder inte att beteendet är rätt.** Buden på 0 och -1 kr gav 201. Förväntat resultat ska utgå från regeln, inte från hur koden fungerar idag.
- **Kontrollera dataeffekten, inte bara statuskoden.** Statuskoden visar vad API:et svarade, men bara datan visar vad som faktiskt hände.
- **Kodgranskning ger misstankar, tester ger bevis.** Avsnitt 9 i `auktionsregler.md` misstänkte felet i B4. K01 och K02 bekräftade det.
- **Ett värde per testfall.** Med ett värde per test syns direkt vilken del av regeln som inte håller.
- **Gränsvärden hittar fel.** Testa precis på gränserna (3, 4, 50 och 51 tecken). Det var vid 51 som 500-felet dök upp.
- **Kontrollera miljön innan jag skyller på koden.** Port 5000 var upptagen av AirPlay, databasanvändaren saknades, och Postman kunde inte skicka trots att API:et svarade. Att testa samma anrop med ett annat verktyg visar snabbt var felet ligger.
- **Postman har en inloggning åt gången per adress.** Ordningen på anropen spelar roll när flera användare ingår i ett test.
- **TDD och karakteriseringstester är olika saker.** TDD: testet skrivs först och är rött av rätt anledning. Karakteriseringstest: testet skrivs efter koden, och då måste jag själv visa att det kan bli rött, till exempel genom att tillfälligt ändra förväntat värde eller ta bort en rad i koden.
- **Ett kompileringsfel är inte ett rött test.** Testet måste bygga för att kunna vara rött av rätt anledning.
- **Kontrollera förberedelsen i Arrange.** Testerna kontrollerar att inloggningen lyckas innan själva anropet. Annars kan ett fel i testdata se ut som ett fel i koden (K19).
- **Vitlista i stället för svartlista.** Att ange vilka tecken som är tillåtna stoppar också tecken man inte tänkt på, som emojis.
- **Granska min egen diff före commit.** `git diff` hittade en bortklippt endpoint, en dubbel `if` och fel indrag innan någon annan behövde se dem.
