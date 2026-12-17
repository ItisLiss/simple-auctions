# Auktionsregler

> **Status: Beslutad av gruppen.** Gruppen ansvarar gemensamt för reglerna. En ändring diskuteras i gruppen innan den görs. När en regel ändras ska tester och övrig dokumentation uppdateras i samma ändring.

Varje regel har ett id (t.ex. `B3`). Använd id:t i testnamn, testmanus och commits, så att det går att följa en regel från dokument till test och kod.

## 1. Auktionsmodell

Tjänsten använder **engelsk auktion (stigande)**. Budgivarna höjer öppet, alla kan se budhistoriken och högsta giltiga bud när sluttiden passeras vinner. Det finns inga dolda bud, inget köp nu-pris och ingen förlängning av sluttiden.

**Produkter:** Hittegods från kollektivtrafiken. Valet styr vilka kategorier som finns (se A6).

Alla belopp anges i svenska kronor (SEK).

**Språk:** Databasen (tabeller, kolumner och data som kategorinamn) och felmeddelanden från API:et är på engelska. Det som visas i konsolen och terminalen är på svenska.

## 2. Användare och behörighet

| Id | Regel |
| --- | --- |
| U1 | Alla kan registrera sig med e-post, användarnamn och lösenord. E-postadressen och användarnamnet måste vara unika. |
| U2 | Alla inloggade användare får skapa auktioner och lägga bud. |
| U3 | Utan inloggning kan man lista auktioner, se enskilda auktioner och se budhistorik. |
| U4 | En användare kan vara **admin**. Admin-egenskapen kan inte sättas via API:et; den sätts direkt i databasen eller via testdata. |
| U5 | Admin får avbryta en pågående eller ej påbörjad auktion (se S5). I övrigt har admin samma rättigheter som andra användare. Anropet är `POST /api/auctions/{id}/cancel`. Lyckat avbrytande ger 204 No Content. Utan inloggning nekas anropet med 401 Unauthorized och för en användare som inte är admin med 403 Forbidden. Finns inte auktionen blir svaret 404 Not Found. Är auktionen redan avslutad eller avbruten blir svaret 409 Conflict med ett meddelande. |
| U6 | En användare ska kunna logga ut med `DELETE /api/auth/login`. Sessionen avslutas och svaret är 204 No Content. Efter utloggning svarar `GET /api/auth/login` med 401 Unauthorized, och åtgärder som kräver inloggning nekas med 401. Om man redan är utloggad ger det också 204, oavsett hur många gånger man loggar ut. |
| U7 | Användaren ska kunna se en lista med "Mina bud". Det är bara användaren själv som får se sina bud. Pågående, avbrutna och avslutade visas. Utan inloggning nekas anropet med 401 Unauthorized. Auktionen visas en gång med användarens högsta bud. För varje auktion visas om användaren leder (pågående), har vunnit (avslutad) eller inte vann. En avbruten auktion har ingen vinnare (V4). Listan sorteras efter användarens senaste bud på auktionen. Senaste budet visas överst. Anropet är `GET /api/users/me/bids` |
| U8 | Användarnamnet ska vara minst 4 och högst 50 tecken långt efter att inledande och avslutande blanksteg tagits bort. Det får bara innehålla bokstäver (a–z, inklusive å, ä och ö), siffror, understreck (`_`), bindestreck (`-`) och punkt (`.`). Mellanslag inuti, `@` och andra tecken är inte tillåtna, så att ett användarnamn aldrig kan förväxlas med en e-postadress vid inloggning (U9). Stora och små bokstäver räknas som samma användarnamn (`Kim` och `kim` är samma), på samma sätt som för e-post. |
| U9 | Inloggning sker med e-post eller användarnamn och rätt lösenord. Anropet är `POST /api/auth/login` med `{ "email", "password" }` eller `{ "username", "password" }`. Saknas både e-post och användarnamn, eller lösenordet, blir svaret 400 Bad Request. Okänd e-post, okänt användarnamn och fel lösenord ger alla 401 Unauthorized med samma svar, så att det inte avslöjas vilka användare som finns. |

## 3. Skapa auktion

| Id | Regel |
| --- | --- |
| A1 | Namn är obligatoriskt, 1–200 tecken efter att inledande och avslutande blanksteg tagits bort. |
| A2 | Beskrivning är obligatorisk, högst 2000 tecken. |
| A3 | Startpris är obligatoriskt, minst 25 kr, högst 10 000 000 kr och med högst två decimaler. |
| A4 | Starttid är frivillig. Utelämnad starttid betyder att auktionen startar direkt, och starttiden sparas då som tidpunkten när auktionen skapades. En angiven starttid får inte ligga i det förflutna. En starttid högst 1 minut bakåt räknas som "nu", eftersom tiden från klienten hinner bli några tiondels sekunder gammal innan servern tar emot den. |
| A5 | Sluttid är obligatorisk och måste vara senare än starttiden. Auktionen ska pågå minst 1 timme och högst 30 dagar. |
| A6 | Auktionen tillhör exakt en kategori ur en fast lista: Clothing (kläder), Accessories (accessoarer), Furniture (möbler), Electronics (elektronik) och Other (övrigt). |
| A7 | Säljaren är den inloggade användaren och tas från sessionen, aldrig från request body. |
| A8 | Alla tider skickas i ISO 8601 med `Z` eller explicit offset och lagras i UTC. |
| A9 | En auktion kan inte ändras eller raderas av säljaren efter att den skapats. |

## 4. Auktionens status

Status lagras inte. Den räknas ut från tiderna och från om auktionen har avbrutits.

| Id | Status | Villkor |
| --- | --- | --- |
| S1 | Ej påbörjad | nu < starttid |
| S2 | Pågående | starttid ≤ nu < sluttid |
| S3 | Avslutad | nu ≥ sluttid |
| S4 | Exakt vid sluttiden räknas auktionen som **avslutad**. Ett bud med servertid lika med sluttiden avvisas. | |
| S5 | Avbruten | admin har avbrutit auktionen. Avbruten gäller före alla andra statusar och kan inte ångras. |

Budets tid sätts av servern. Klientens klocka påverkar aldrig om ett bud kommer i tid.

## 5. Bud

| Id | Regel |
| --- | --- |
| B1 | Man måste vara inloggad för att lägga bud. |
| B2 | Bud kan bara läggas på en **pågående** auktion. Bud på ej påbörjad, avslutad eller avbruten auktion avvisas. |
| B3 | Säljaren får inte buda på sin egen auktion. |
| B4 | Beloppet ska vara större än 0, högst 10 000 000 kr och ha högst två decimaler. |
| B5 | **Första budet** måste vara minst lika med startpriset. |
| B6 | **Följande bud** måste vara minst *högsta bud + minsta höjning*. |
| B7 | Minsta höjning är ett fast belopp på 10 kr. |
| B8 | En budgivare som redan har högsta budet får inte höja sitt eget bud. Budet avvisas med 409 Conflict och meddelandet "You already have the highest bid. You can't bid again until someone else has outbid you." |
| B9 | Bud kan inte ändras eller dras tillbaka. |
| B10 | Två samtidiga bud prövas ett i taget mot det aktuella högsta budet. Det bud som sparas först gäller. Det andra prövas mot det nya högsta budet och avvisas om det inte når upp till B6. |

## 6. Vinnare och slutpris

| Id | Regel |
| --- | --- |
| V1 | Vinnaren är den som har högsta giltiga bud när auktionen är avslutad. |
| V2 | Slutpriset är vinnarens bud. |
| V3 | Utan bud har auktionen ingen vinnare och inget slutpris. |
| V4 | En avbruten auktion har ingen vinnare, även om den har bud. Buden finns kvar i historiken. |
| V5 | Under pågående auktion visas aktuellt pris (högsta budet), men ingen vinnare. |

## 7. Lista och filtrera auktioner

Gäller `GET /api/auctions`. Alla får lista auktioner utan inloggning (U3). Filter, sortering och riktning anges som parametrar i adressen och kan kombineras, till exempel `GET /api/auctions?status=Active&categoryId=4&sort=price&order=asc`.

| Id | Regel |
| --- | --- |
| F1 | Utan filter visas bara **pågående** auktioner (S2). Andra statusar, eller alla auktioner, visas med filtret `status` (F2). |
| F2 | Filtrera på status med `?status=` och ett av värdena `NotStarted`, `Active`, `Ended`, `Cancelled` eller `All`. `All` visar alla auktioner oavsett status, även avbrutna. Statusen räknas ut enligt S1–S5 när listan hämtas. |
| F3 | Filtrera på kategori med `?categoryId=` och ett id ur den fasta listan (A6). Kan kombineras med `status`. |
| F4 | Sortera med `?sort=` och ett av värdena `endTime` (sluttid), `startTime` (starttid), `price` (aktuellt pris) eller `bids` (antal bud). Aktuellt pris är högsta budet, eller startpriset om auktionen saknar bud. Utan `sort` sorteras listan på `endTime`. |
| F5 | Välj riktning med `?order=asc` (stigande) eller `?order=desc` (fallande). Utan `order` gäller: `endTime` stigande (slutar snart först), `startTime` fallande (nyast först), `price` stigande (billigast först) och `bids` fallande (flest bud först). |
| F6 | Auktioner med samma värde i det som sorteras ordnas efter id, stigande, så att ordningen alltid blir densamma. |
| F7 | Ett ogiltigt värde i `status`, `categoryId`, `sort` eller `order` avvisas med 400 och ett meddelande som anger de tillåtna värdena. Filtret ignoreras aldrig tyst. Det gäller även `categoryId` som inte är ett heltal, till exempel `?categoryId=abc`, som ger samma sorts meddelande som de andra filtren. Värdena är skiftlägesokänsliga, så `active` och `Active` betyder samma sak. |
| F8 | Varje auktion i listan visar samma fält som när en auktion skapas, plus `status`, `currentPrice` (aktuellt pris enligt F4) och `bidCount` (antal bud). |

## 8. Egna auktioner

Gäller `GET /api/users/me/auctions`. Användaren ser de auktioner som hen själv har skapat, på samma sätt som "Mina bud" (U7) visar de egna buden.

| Id | Regel |
| --- | --- |
| E1 | Anropet är `GET /api/users/me/auctions`. |
| E2 | Man måste vara inloggad. Utan inloggning nekas anropet med 401 Unauthorized. |
| E3 | Listan visar bara auktioner där den inloggade användaren är säljare. Säljaren tas från sessionen, aldrig från adressen eller request body (A7). |
| E4 | Utan filter visas **alla** egna auktioner oavsett status, även ej påbörjade, avslutade och avbrutna. Det skiljer sig från F1, eftersom säljaren vill se hela sin historik. |
| E5 | Samma filter, sortering och riktning som för listan gäller (F2–F7), till exempel `?status=Active&sort=price`. Ett ogiltigt värde avvisas med 400 och samma meddelande som i F7. |
| E6 | Varje auktion visar samma fält som i listan (F8), alltså även `status`, `currentPrice` och `bidCount`. |
| E7 | En användare som inte har skapat några auktioner får 200 OK med en tom lista, inte 404. |

## 9. Gränsfall

| Fall | Förväntat resultat | Regel |
| --- | --- | --- |
| Startpris 24,99 kr | Avvisas | A3 |
| Startpris exakt 25 kr | Godkänt | A3 |
| Budgivaren med högsta budet budar igen | Avvisas med 409 och meddelande | B8 |
| Inga bud när auktionen avslutas | Ingen vinnare, inget slutpris | V3 |
| Ett enda bud (≥ startpris) | Den budgivaren vinner till sitt eget bud | V1, V2 |
| Första bud exakt lika med startpris | Godkänt | B5 |
| Första bud 0,01 kr under startpris | Avvisas | B5 |
| Bud exakt högsta bud + minsta höjning | Godkänt | B6 |
| Bud lika med nuvarande högsta bud | Avvisas, så två lika bud kan inte uppstå | B6 |
| Bud 0, negativt eller med tre decimaler | Avvisas | B4 |
| Bud över 10 000 000 kr | Avvisas med 400, inte ett serverfel | B4 |
| Bud 1 ms före sluttiden | Godkänt | S2 |
| Bud exakt vid eller efter sluttiden | Avvisas | S4, B2 |
| Bud på ej påbörjad auktion | Avvisas | B2 |
| Säljaren budar på egen auktion | Avvisas | B3 |
| Två bud med samma belopp samtidigt | Det första som sparas godkänns, det andra avvisas | B10 |
| Admin avbryter auktion med bud | Status avbruten, ingen vinnare, buden finns kvar | S5, V4 |
| Vanlig användare försöker avbryta | Nekas med 403 | U5 |
| Admin avbryter en redan avslutad eller avbruten auktion | Nekas med 409 och ett meddelande | U5 |
| Användarnamn med 3 tecken | Avvisas | U8 |
| Användarnamn med exakt 4 respektive 50 tecken | Godkänt | U8 |
| Registrera `Kim` när `kim` redan finns | Avvisas, samma användarnamn | U1, U8 |
| Användarnamn `" anna "` med blanksteg runt | Sparas som `anna` | U8 |
| Användarnamn med 3 tecken plus blanksteg runt (`" kim "`) | Avvisas, blankstegen räknas inte | U8 |
| Användarnamn med `_`, `-`, `.` eller å/ä/ö, t.ex. `anna-maria.ö_1` | Godkänt | U8 |
| Användarnamn med `@`, t.ex. `kim@home` | Avvisas | U8 |
| Användarnamn med mellanslag inuti, t.ex. `kim larsson` | Avvisas | U8 |
| Användarnamn med andra tecken, t.ex. `kim!` eller en emoji | Avvisas | U8 |
| Inloggning med användarnamn och rätt lösenord | Godkänt | U9 |
| Inloggning med e-post och rätt lösenord | Godkänt | U9 |
| Utloggning två gånger i rad | Lyckas med 204 båda gångerna | U6 |
| Bud efter utloggning | Nekas med 401 | U6, B1 |
| Mina bud utan inloggning | Nekas med 401 | U7 |
| Flera bud på samma auktion | Auktionen visas en gång med högsta budet | U7 |
| Hade högsta bud på avbruten auktion | Visas, men inte som vunnen | U7, V4 |
| Inloggning med `Buyer` när användarnamnet är `buyer` | Godkänt, samma användarnamn | U8, U9 |
| Inloggning med användarnamn med blanksteg runt (`" buyer "`) | Godkänt, blankstegen tas bort | U8, U9 |
| Inloggning med okänt användarnamn | Nekas med 401 | U9 |
| Inloggning med rätt användarnamn och fel lösenord | Nekas med 401 | U9 |
| Inloggning utan e-post och utan användarnamn | Nekas med 400 | U9 |
| Lista utan filter | Bara pågående auktioner, sluttid stigande | F1, F4, F5 |
| Lista med `?status=Ended` | Bara avslutade auktioner, inte avbrutna | F2, S5 |
| Lista med `?status=All` | Alla auktioner, även ej påbörjade, avslutade och avbrutna | F2 |
| Lista med `?status=Active&categoryId=5` | Bara pågående auktioner i kategorin Other | F2, F3 |
| Sortera på pris när en auktion saknar bud | Startpriset räknas som aktuellt pris | F4 |
| Avbruten auktion med bud i listan eller detaljvyn | `currentPrice` är fortfarande högsta budet. Ingen vinnare syns på att `winnerId` och `finalPrice` är `null` | F8, V4 |
| Två auktioner med samma sluttid | Den med lägst id först | F6 |
| `?sort=abc`, `?order=up` eller `?status=Sold` | Avvisas med 400 och tillåtna värden | F7 |
| `?categoryId=99` | Avvisas med 400 | F3, F7, A6 |
| `?categoryId=abc` | Avvisas med 400 och vårt meddelande, inte .NET:s eget fel | F7 |
| Auktion som pågår exakt 1 timme respektive exakt 30 dagar | Godkänt | A5 |
| Auktion som pågår 1 sekund under 1 timme eller 1 sekund över 30 dagar | Avvisas med 400 | A5 |
| Starttid om 10 dagar och pågår 30 dagar | Godkänt, längden räknas från starttiden | A5 |
| Starttid 1 minut bakåt | Godkänt, räknas som nu | A4 |
| Starttid 1 minut och 1 sekund bakåt | Avvisas med 400 | A4 |
| Sluttid lika med eller före starttiden | Avvisas med 400 och eget meddelande | A5 |
| Namn med exakt 200 tecken | Godkänt | A1 |
| Namn med 201 tecken | Avvisas med 400 och eget meddelande | A1 |
| Namn som saknas, är tomt eller bara har blanksteg | Avvisas med 400 och eget meddelande | A1 |
| Namn med blanksteg runt (`"  Lampa  "`) | Godkänt och sparas som `Lampa` | A1 |
| Namn med 200 tecken plus blanksteg runt | Godkänt, blankstegen räknas inte | A1 |
| Mina auktioner utan inloggning | Nekas med 401 | E2 |
| Mina auktioner utan filter | Alla egna auktioner, även avslutade och avbrutna | E4 |
| Mina auktioner visar inte andras auktioner | Bara auktioner där jag är säljare | E3 |
| Mina auktioner för en användare utan auktioner (t.ex. `buyer`) | 200 med tom lista | E7 |
| Mina auktioner med `?status=Sold` | Avvisas med 400 och tillåtna värden | E5, F7 |

## 10. Statuskoder

| Situation | Statuskod |
| --- | --- |
| Ogiltiga indata: felaktigt belopp (0, negativt, fler än två decimaler eller över 10 000 000 kr), namn, tider, okänd kategori, ogiltigt filter eller ogiltig sortering (F7) | 400 Bad Request |
| Inte inloggad | 401 Unauthorized |
| Inloggad men saknar behörighet (säljare budar, icke-admin avbryter) | 403 Forbidden |
| Auktionen finns inte | 404 Not Found |
| Budet är för lågt (under startpriset eller under högsta bud + minsta höjning), budgivaren leder redan (B8) eller auktionen är inte pågående | 409 Conflict |

## 11. Nuläge i koden jämfört med reglerna

Den första genomläsningen av startkoden gjordes 2026-11-30. Avsnittet är uppdaterat 2026-12-17, efter att reglerna implementerats och testats. Det som är kvar finns också bland de kvarvarande riskerna i `docs/testplan.md`, avsnitt 8. Luckan i testtäckningen från L108, att GET-endpointsen saknade API-tester, är åtgärdad i #68.

### Åtgärdat sedan startkoden

| Regel | Startkoden 2026-11-30 | Nu | Verifierat i |
| --- | --- | --- | --- |
| B2 | Bud togs emot även efter sluttiden | `BidRules.ValidateStatus` avvisar bud på auktioner som inte är `Active` (409) | `BidRulesTests`, Kims API-test `B2_Bid_on_ended_auction_returns_409` i `BidTests`, helhetstestet mapp 06 och 08 |
| B3 | Säljaren kunde buda på sin egen auktion | `BidRules.ValidateBidder` (403) | `BidRulesTests`, Kims API-test `B3_Seller_bid_on_own_auction_returns_403` i `BidTests`, helhetstestet mapp 06 |
| B4 | 0 och negativa belopp godkändes | `BidRules.Validate` avvisar belopp som inte är större än 0 (400) | `BidRulesTests`, helhetstestet "Bud på 0 kr (B4)" |
| B5, B6 | Ingen kontroll mot startpris eller tidigare bud | `BidRules.ValidateAmount` (409) | `BidRulesTests`, Kims API-test `B5_First_bid_below_start_price_returns_409` och `B6_Bid_below_highest_bid_plus_10_returns_409` i `BidTests`, helhetstestet mapp 06 |
| A1–A6 | Beskrivning, startpris, starttid och kategori saknades, och namnet kontrollerades med ett gemensamt meddelande | `AuctionRules` med ett meddelande per regel (400) | Enhetstester och Postman L37–L107, Kims API-tester (#58, #62) |
| S1, S5 | Ej påbörjad och avbruten saknades | `AuctionStatusRules.GetStatus` och `cancelled_at` | L47–L48, Kims API-test (#63) |
| U7 | "Mina bud" svarade alltid med en tom lista | `BidRepository.GetByBuyer` och `MyBidRules.GetResult`: en rad per auktion med högsta egna bud, senaste först, och resultatet `Leading`, `Outbid`, `Won` eller `Lost`. Avbruten auktion ger `Lost` (V4) | Kims `MyBidRulesTests`, `BidRepositoryTests` och `MyBidsTests` (#81, K35), helhetstestet mapp 06, 07 och 08 (L115) |
| U4 | Admin-roll saknades | `users.is_admin`, som inte kan sättas via API:et | Kims API-test `U4_Register_with_isAdmin_true_does_not_give_admin` (#78, K34), helhetstestet "isAdmin i registreringen ger inte admin (U4)" (L110) |

### Kvar

| Regel | Så fungerar koden idag | Var |
| --- | --- | --- |
| B4 | **Maxbeloppet 10 000 000 kr kontrolleras inte.** Ett bud på 20 000 000 kr gav 201 (L113). | `Rules/BidRules.cs`, `Validate` |
| B4 | Kolumnen `amount` är `DECIMAL(12,2)`. Ett belopp över 9 999 999 999,99 ger troligen ett databasfel (500) i stället för 400. Inte testat. | `Database/script.sql` |
| B10 | Kontroll och insättning sker inte i en transaktion, så två samtidiga bud kan båda godkännas. | `Repositories/BidRepository.cs`, `Create` |
| Alla | Tom eller ogiltig JSON ger 500 i stället för 400, eftersom felet uppstår innan vår kod körs (D01, D09). | Hela API:et |

### Stämmer med reglerna

| Regel | Så fungerar koden | Var |
| --- | --- | --- |
| S4 | Auktionen räknas som avslutad när `nu >= sluttid`. | `Rules/AuctionStatusRules.cs`, `GetStatus` |
| V1 | Vid lika belopp vinner budet med lägst id, alltså det tidigaste. Med B6 kan lika bud inte uppstå. | `Repositories/BidRepository.cs`, `GetByAuction` |

## 12. Utanför omfattningen

Betalning, leverans, ändring och radering av auktioner, ändring av konto och lösenord, återställning av lösenord, notifieringar samt andra auktionstyper.
