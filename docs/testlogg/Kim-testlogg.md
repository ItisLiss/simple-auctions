# Testlogg – Kim

Här loggar jag alla tester och kontroller jag kör, både de som går igenom och de som misslyckas. Misslyckade tester analyserar jag: ligger felet i koden, testet, testdatan eller miljön?

**Mina ansvarsområden:** Användare och behörighet (admin-roll, avbryta auktion, auktioner jag budat på, tillåten och nekad åtkomst), automatiserade API-tester samt CI/CD (GitHub Actions, statisk analys, dependency gate, deploy och secrets). Korstestar bud och avslut (Darias del).

**Typ:** Bygge, Manuell, Enhet, Integration, API (automatiserat), Miljö

## Logg

| Id | Datum | Vad testades | Typ | Förväntat | Faktiskt | Resultat | Analys och åtgärd | AI-stöd |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| K01 | 2026-12-01 | Bud på 0 kr som inloggad köpare, `POST /api/auctions/{id}/bids` med `{"amount": 0}` (Postman) | Manuell | 400 Bad Request, budet sparas inte (B4: beloppet ska vara större än 0) | 201 Created, budet sparades och syns i auktionens budhistorik | ❌ Underkänt | **Fel i koden.** `BidRules.Validate` kontrollerar bara antalet decimaler, inte att beloppet är större än 0. Bekräftar observationen om B4 i avsnitt 9 i `auktionsregler.md`. Åtgärd: B4 implementeras med TDD (Daria). Testfallet blir regressionstest. | Ja |
| K02 | 2026-12-01 | Bud på -1 kr som inloggad köpare, `{"amount": -1}` (Postman) | Manuell | 400 Bad Request, budet sparas inte (B4) | 201 Created, budet sparades och syns i auktionens budhistorik | ❌ Underkänt | **Fel i koden.** Samma orsak som K01: negativa belopp har inga decimaler och går därför igenom `BidRules.Validate`. Åtgärd: samma som K01. | Ja |
| K03 | 2026-12-01 | Bud på 10,005 kr som inloggad köpare, `{"amount": 10.005}` (Postman) | Manuell | 400 Bad Request, budet sparas inte (B4: högst två decimaler) | 400 Bad Request, budet sparades inte | ✅ Godkänt | Decimalregeln i `BidRules.Validate` fungerar. | Ja |
| K04 | 2026-12-01 | Första CI-flödet i GitHub Actions (`.github/workflows/ci.yml`), kört av PR från `kim/ci-bygg-och-test` mot `dev` | Bygge | Koden hämtas, .NET installeras enligt `global.json`, `dotnet test` bygger solution och kör alla tester grönt | Alla steg gröna: Hämta koden, Installera .NET, Bygg och kör tester. Det enda testet i solution (`StartupTests`) kördes. [Körning 46669318827](https://github.com/ItisLiss/simple-auctions/actions/runs/46669318827) | ✅ Godkänt | Visar att bygget och testerna fungerar i en ren miljö och inte bara lokalt. Ännu inte visat att CI blir rött vid ett fel; det kontrolleras med en avsiktlig feländring senare. Integrationstester mot MySQL ingår inte än. | Ja |

## Lärdomar

- **Gammal testdata gör resultat svårtolkade.** När jag körde testerna låg gamla bud kvar i auktionen, bland annat ett mycket högt bud från tidigare utforskande. Därför gick det inte att se vilket bud som kom från vilket test, och `currentPrice` sa ingenting om det nya budet. Jag löste det med en ny auktion utan bud. Det visar varför integrations- och API-testerna behöver en separat testdatabas med känd och återställbar testdata.
- **Ett lyckat anrop betyder inte att beteendet är rätt.** Buden på 0 och -1 kr gav 201 Created, alltså "lyckades" de tekniskt. Det var först när jag jämförde med regel B4 som det syntes att de borde ha nekats. Förväntat resultat ska därför alltid utgå från regeln och inte från hur koden fungerar idag.
- **Kontrollera dataeffekten, inte bara statuskoden.** Efter varje bud hämtade jag auktionen för att se om budet faktiskt sparades. Statuskoden visar vad API:et svarade, men bara databasen visar vad som hände.
- **Kodgranskning ger misstankar, tester ger bevis.** Avsnitt 9 i `auktionsregler.md` angav att 0 och negativa belopp *verkar* godkännas. K01 och K02 bekräftar det med faktiska körningar.
- **Ett värde per testfall.** Jag delade upp B4 i tre testfall (0 som gränsvärde, -1 som ekvivalensklass för negativa tal, 10,005 som gränsvärde för decimaler). Om allt hade legat i ett test hade jag inte vetat vilken del av regeln som inte håller.
- **Kontrollera miljön innan jag skyller på koden.** Under uppsättningen fick jag 403 på port 5000, men svaret kom från macOS AirPlay-mottagare (headern `Server: AirTunes`) och inte från API:et. Jag fick också 500 eftersom databasanvändaren saknades för den host som Docker ansluter från. Båda felen låg i miljön och inte i koden.
- **Postman har en inloggning åt gången per adress.** När jag loggade in som säljaren ersattes köparens session. Ordningen på anropen spelar därför roll när flera användare ingår i ett test.