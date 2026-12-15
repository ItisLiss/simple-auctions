# Testlogg – Daria

Här loggar jag alla tester och kontroller jag kör, både de som går igenom och de som misslyckas. Misslyckade tester analyserar jag: ligger felet i koden, testet, testdatan eller miljön?

**Mina ansvarsområden:** Bud och avslut (person A), testplan och kravdokument

**Typ:** Bygge, Manuell, Enhet, Integration, API (automatiserat), Miljö

## Logg

Utforskande testning av startkoden i Postman, innan något ändrats. Förutsättning om inget annat står: API:et körs lokalt, inloggad som `seller@example.test`, auktion 1 finns och är skapad av samma användare.

| Id | Datum | Vad testades | Typ | Förväntat | Faktiskt | Resultat | Analys och åtgärd | AI-stöd |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| D01 | 2026-11-30 | POST /api/users utan body | Manuell | 400 Bad Request | 500 Internal Server Error | ❌ Underkänt | **Fel i koden.** API:et kan inte läsa en tom body och kraschar i stället för att svara 400. Gäller hela API:et, inte bara bud. Ta upp med gruppen. | Ja |
| D02 | 2026-11-30 | Säljaren budar på sin egen auktion, amount 10 | Manuell | 403 Forbidden (B3) | 201 Created | ❌ Underkänt | **Fel i koden.** Ingen kontroll av säljare i `BidRepository.Create`. Ska fixas med TDD. | Ja |
| D03 | 2026-11-30 | Bud utan inloggning, amount 10 | Manuell | 401 Unauthorized (B1) | 401 Unauthorized | ✅ Godkänt | Fungerar. Sessionen hade gått ut efter 30 minuter, så testet visar också att inloggningen krävs. | Nej |
| D04 | 2026-11-30 | amount = 0 | Manuell | 400 Bad Request (B4) | 201 Created | ❌ Underkänt | **Fel i koden.** `BidRules.Validate` kollar bara decimaler, inte att beloppet är större än 0. Ska fixas med TDD. | Nej |
| D05 | 2026-11-30 | amount = -5 | Manuell | 400 Bad Request (B4) | 201 Created | ❌ Underkänt | Samma orsak som D04 (samma ekvivalensklass: belopp ≤ 0). | Ja |
| D06 | 2026-11-30 | amount = 10.555 (tre decimaler) | Manuell | 400 Bad Request (B4) | 400, "Amount must have at most two decimal places." | ✅ Godkänt | Den enda budregeln som finns i koden fungerar. | Nej |
| D07 | 2026-11-30 | amount = 5, lägre än högsta bud (10) | Manuell | 400 Bad Request (B6) | 201 Created | ❌ Underkänt | **Fel i koden.** Ingen jämförelse med tidigare bud. | Ja |
| D08 | 2026-11-30 | amount = 26, över maxbelopp 25 kr | Manuell | 400 Bad Request (B4) | 201 Created | ❌ Underkänt | **Fel i koden.** Inget maxbelopp finns. Maxbeloppet 25 kr behöver bekräftas av gruppen. | Nej |
| D09 | 2026-11-30 | Tom body | Manuell | 400 Bad Request | 500 Internal Server Error | ❌ Underkänt | Samma orsak som D01. | Ja |
| D10 | 2026-11-30 | Bud på auktion 999 som inte finns | Manuell | 404 Not Found | 404 Not Found | ✅ Godkänt | Fungerar. | Delvis |
| D11 | 2026-11-30 | amount = "abc" (text i stället för tal) | Manuell | 400 Bad Request | 500 Internal Server Error | ❌ Underkänt | Samma orsak som D01: ogiltig JSON kraschar API:et. | Delvis |
| D12 | 2026-11-30 | amount = 10.55 (gränsvärde, exakt två decimaler) | Manuell | Godkänns av decimalregeln | 201 Created | ✅ Godkänt | Gränsvärdet för decimaler fungerar. | Ja |
| D13 | 2026-11-30 | Annan användare (`buyer@example.test`) budar 20 på auktion 1 där högsta bud är 26 | Manuell | 400 Bad Request (B6) | 201 Created | ❌ Underkänt | **Fel i koden.** Visar att felet i D07 inte beror på att säljaren budade. | Ja |
| D14 | 2026-11-30 | Bud på auktion 2 cirka 18 sekunder efter sluttiden | Manuell | Avvisas (B2, S4) | 201 Created | ❌ Underkänt | **Fel i koden.** Ingen kontroll av sluttid när bud sparas. Hög risk. | Ja |
| D15 | 2026-11-30 | GET /api/auctions/2 efter D14 | Manuell | Ingen vinnare, budet kom för sent | `ended: true`, `winnerId: 2` | ❌ Underkänt | Följd av D14: ett bud efter sluttiden blir vinnare. Hög risk. | Ja |
| D16 | 2026-12-03 | Regressionstest av D04 efter B4: amount = 0 | Manuell | 400 Bad Request (B4) | 400, "Amount must be greater than 0." | ✅ Godkänt | Rättningen av B4 (PR #7) fungerar i API:et. Testat på dev (commit d6629b9), port 5050. Förut gav samma test 201 (D04). | Ja |
| D17 | 2026-12-03 | Regressionstest av D05 efter B4: amount = -5 | Manuell | 400 Bad Request (B4) | 400, "Amount must be greater than 0." | ✅ Godkänt | Negativa belopp nekas nu också. Samma ekvivalensklass som D16. | Ja |
| D18 | 2026-12-03 | Regressionstest: vanligt bud efter B4, amount = 30 | Manuell | 201 Created | 201 Created | ✅ Godkänt | Rättningen har inte förstört vanliga bud. | Ja |
| D19 | 2026-12-03 | Omprövning av D08: amount = 26 | Manuell | 201 Created (B4: max är 10 000 000 kr) | 201 Created | ✅ Godkänt | **Fel i testet i D08, inte i koden.** I D08 trodde jag att 25 kr var maxbelopp. Men 25 kr är vad auktionerna börjar på. Enligt B4 är max 10 000 000 kr, så 201 är rätt. | Ja |
| D20 | 2026-12-03 | GET ny auktion 4 utan bud medan den pågår | Manuell | `ended: false`, `currentPrice: null`, `winnerId: null` (V5) | Samma | ✅ Godkänt | Status och pris visas rätt innan första budet. Ny auktion för att gammal testdata inte ska störa. | Ja |
| D21 | 2026-12-03 | `buyer@example.test` budar 30 på auktion 4 | Manuell | 201 Created | 201 Created | ✅ Godkänt | Första budet på auktionen. | Ja |
| D22 | 2026-12-03 | Samma köpare, som redan leder med 30, budar 45 | Manuell | Avvisas (B8, gruppen bestämde "Nej") | 201 Created | ❌ Underkänt | **Fel i koden.** Ingen kontroll av vem som har högsta budet. | Ja |
| D23 | 2026-12-03 | `buyer2@example.test` budar exakt högsta bud + 10 kr (45 → 55) | Manuell | 201 Created (B6, B7) | 201 Created | ✅ Godkänt | Gränsvärde: exakt minsta höjning ska godkännas. Men det säger inget om att B6 finns, eftersom alla bud godkänns (se D24). | Ja |
| D24 | 2026-12-03 | `buyer@example.test` budar 64.99 när högsta bud är 55 (minst 65 krävs) | Manuell | Avvisas (B6, B7) | 201 Created | ❌ Underkänt | **Fel i koden.** Gränsvärde 0,01 kr under minsta höjning. Ingen kontroll av minsta höjning. | Ja |
| D25 | 2026-12-03 | `buyer2@example.test` budar 64.99, lika med högsta bud | Manuell | Avvisas (B6) | 201 Created | ❌ Underkänt | **Fel i koden.** Två lika bud finns nu på auktionen (id 14 och 15). Det tidigaste (id 14) visas först och räknas som högsta. | Ja |
| D26 | 2026-12-03 | GET auktion 4 efter D21–D25 | Manuell | `ended: false`, `currentPrice` = högsta bud, `winnerId: null` (V5) | `ended: false`, `currentPrice: 64.99`, `winnerId: null` | ✅ Godkänt | Status visas rätt under pågående auktion. | Ja |
| D27 | 2026-12-03 | `DELETE /api/auctions/4/bids` | Manuell | Går inte att ta bort bud (B9) | 405 Method Not Allowed | ✅ Godkänt | Det finns ingen endpoint för att ta bort bud. | Ja |
| D28 | 2026-12-03 | Utloggad (`DELETE /api/auth/login` gav 204), sedan GET auktion 4 | Manuell | 200, buden syns utan inloggning (U3) | 200, alla 5 bud syns | ✅ Godkänt | Utloggningen gav också 204 som i U6. | Ja |
| D29 | 2026-12-03 | GET avslutad auktion 5 utan bud | Manuell | `ended: true`, `currentPrice: null`, `winnerId: null` (V3) | Samma | ✅ Godkänt | Auktion utan bud får ingen vinnare. | Ja |
| D30 | 2026-12-03 | Skapa auktion med sluttid lika med "nu" | Manuell | 400 Bad Request | 400, "Name (1–200 characters) and a future endTime are required." | ✅ Godkänt | Upptäcktes av misstag när jag räknade fel på tiden. Gäller auktioner (Lisettes del), inte bud. | Nej |
| D31 | 2026-12-09 | TDD av statusregeln S1–S5 (`AuctionStatusRules.GetStatus`): före starttid, exakt vid sluttiden och avbruten auktion | Enhet | Röd först, sedan grön för varje regel | Tre röda commits följda av tre gröna. `dotnet test tests/SimpleAuctions.UnitTests`: failed 0 | ✅ Godkänt | Tiden "nu" skickas in som parameter, så att testet kan använda exakt sluttiden (S4) utan att vänta. Avbruten kontrolleras först, eftersom S5 gäller före alla andra statusar. Integrations- och API-testerna kördes inte här, eftersom min lokala testdatabas inte är uppsatt än (fel i miljön, inte i koden). | Ja |
| D32 | 2026-12-11 | TDD av budreglerna i `BidRules`: B3 (`ValidateBidder`), B2 (`ValidateStatus`), B5 och B6/B7 (`ValidateAmount`), B8 (`ValidateLeader`) | Enhet | Röd först, sedan grön för varje regel | Fem röda commits följda av fem gröna. `dotnet test tests/SimpleAuctions.UnitTests`: failed 0 | ✅ Godkänt | Testerna bygger på avvikelserna från den manuella testningen: D02 (B3), D14 (B2), D24 och D25 (B6/B7), D22 (B8). Gränsvärden: 24,99 kr mot startpris 25 (B5) och 64,99 mot högsta bud 55 (B7). Reglerna är inte kopplade till API:et än, det görs i BidRepository i nästa steg. | Ja |
| D33 | 2026-12-11 | TDD av vinnarreglerna i `WinnerRules`: V1 (`GetWinnerId`, avslutad auktion), V4 (avbruten auktion med bud) och V2 (`GetFinalPrice`) | Enhet | Röd först, sedan grön för varje regel | En röd commit för varje regel, sedan grön. `dotnet test tests/SimpleAuctions.UnitTests`: failed 0 | ✅ Godkänt | Vinnare och slutpris finns bara när auktionen är avslutad. En avbruten auktion har ingen vinnare, även om den har bud (V4). Lisette använder reglerna i `GET /api/auctions/{id}` (PR #36). | Ja |
| D34 | 2026-12-13 | API-tester för budreglerna i `BidTests`: B3 (säljaren budar), B2 (avslutad auktion), B8 (ledaren höjer), B6 (för liten höjning) och B5 (under startpris) | API | Röd först. Sedan 403 för B3 och 409 för de andra | Röd commit: alla fem fick 201. Efter inkopplingen i `BidRepository`: failed 0 | ✅ Godkänt | Reglerna från D32 är nu kopplade till API:et. Samma fall som avvikelserna i D02, D14, D22 och D24. Första CI-körningen på PR #40 blev röd, eftersom jag hade glömt att committa `BidEndpoints.cs`. Efter en ny commit blev CI grön. | Ja |
| D35 | 2026-12-14 | Meddelandet för B8 i `BidRules.ValidateLeader` | Granskning | Samma text som i `auktionsregler.md` | Texten var kortare än den vi bestämt | ❌ Underkänt | **Fel i koden.** Lisette hittade det i sin korstestning (PR #35). Rättat i PR #42, enhetstesterna gröna efteråt. | Ja |
| D36 | 2026-12-14 | TDD av aktuellt pris, `WinnerRules.GetCurrentPrice`: med bud (V5) och utan bud (F4) | Enhet | Röd först, sedan grön | Röd: kompileringsfel, metoden fanns inte. Grön: failed 0, CI grön (PR #47) | ✅ Godkänt | Upptäcktes i granskningen av PR #41: listan visar startpriset när bud saknas (F4), men `AuctionDetailsDto` gav null. Nu finns en gemensam metod som både listan och detaljerna kan använda. | Ja |
| D37 | 2026-12-15 | Regressionstest av D02: `seller@example.test` budar 200 på sin egen auktion 1 | Manuell | 403 Forbidden (B3) | 403 Forbidden | ✅ Godkänt | Rättningen fungerar i API:et. Förut gav samma test 201 (D02). Testat på dev efter PR #40 och #42, databasen återställd med seed. | Ja |
| D38 | 2026-12-15 | Regressionstest av D14: `buyer2@example.test` budar 100 på avslutad auktion 3 | Manuell | 409 Conflict (B2) | 409 Conflict | ✅ Godkänt | Man kan inte längre buda efter sluttiden. Det var det allvarligaste felet från början (D14, D15). | Ja |
| D39 | 2026-12-15 | Regressionstest av D24: `buyer2@example.test` budar 129.99 på auktion 1, högsta bud 120 | Manuell | 409 Conflict (B6, B7) | 409 Conflict | ✅ Godkänt | Samma gränsvärde som i D24, 0,01 kr under minsta höjning, men på seed-auktionen. | Ja |
| D40 | 2026-12-15 | `buyer2@example.test` budar 24.99 på auktion 7 utan bud, startpris 25 | Manuell | 409 Conflict (B5) | 409 Conflict | ✅ Godkänt | Gränsvärde 0,01 kr under startpriset. | Ja |
| D41 | 2026-12-15 | Regressionstest av D22: `buyer@example.test`, som leder med 120, budar 200 på auktion 1 | Manuell | 409 Conflict (B8) med meddelandet från `auktionsregler.md` | 409 Conflict | ✅ Godkänt | Ledaren kan inte höja sitt eget bud. Förut gav samma test 201 (D22). | Ja |
| D42 | 2026-12-15 | `buyer2@example.test` budar exakt högsta bud + 10 kr (120 → 130) på auktion 1 | Manuell | 201 Created (B6, B7) | 201 Created | ✅ Godkänt | Gränsvärde: exakt minsta höjning godkänns. Rättningarna har inte förstört vanliga bud. | Ja |
| D43 | 2026-12-15 | GET auktion 1 efter D37–D42 | Manuell | `status: Active`, `currentPrice: 130`, `winnerId` och `finalPrice` null (V5), bara godkända bud i historiken | Samma. Fyra bud: 100, 110, 120 och 130 | ✅ Godkänt | De avvisade buden i D37–D41 sparades inte i databasen. | Ja |
## Lärdomar

- Nästan alla budregler saknas i startkoden. Bara antalet decimaler kontrolleras.
- Det allvarligaste felet är att man kan buda efter sluttiden och ändå vinna (D14, D15).
- Fel JSON eller tom body ger 500 i stället för 400 i hela API:et (D01, D09, D11).
- D02, D07, D13 och D14 blir underlag för mina enhetstester med TDD. D04 och D05 är redan rättade (B4, D16–D17).
- Ett test kan också vara fel. I D08 utgick jag från fel regel. Därför ska förväntat resultat alltid komma från auktionsreglerna.