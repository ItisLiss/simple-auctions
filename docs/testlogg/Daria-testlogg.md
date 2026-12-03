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

## Lärdomar

- Nästan alla budregler saknas i startkoden. Bara antalet decimaler kontrolleras.
- Det allvarligaste felet är att man kan buda efter sluttiden och ändå vinna (D14, D15).
- Fel JSON eller tom body ger 500 i stället för 400 i hela API:et (D01, D09, D11).
- - D02, D07, D13 och D14 blir underlag för mina enhetstester med TDD. D04 och D05 är redan rättade (B4, D16–D17).
- Ett test kan också vara fel. I D08 utgick jag från fel regel. Därför ska förväntat resultat alltid komma från auktionsreglerna.