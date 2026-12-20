# Testplan – Simple Auctions

## 1. Syfte och omfattning
Testplanen beskriver hur vi testar auktions-API:et för hittegods från kollektivtrafiken (engelsk auktion).
Målet är att API:et följer reglerna i `auktionsregler.md`, och att fel hittas tidigt.

**Det här testas:**
- Användare: registrering, inloggning, utloggning och admin (U1–U9)
- - Egna auktioner för säljaren (E1–E7)
- Status för en auktion (S1–S5)
- Bud (B1–B10)
- Vinnare och slutpris (V1–V5)

**Det här testas inte:**
- Ett grafiskt gränssnitt (projektet har bara ett API)
- Prestanda och många användare samtidigt (lasttester)

## 2. Testnivåer
| Nivå | Vad testas | Verktyg | Exempel |
| --- | --- | --- | --- |
| Enhetstester | Regler utan databas | xUnit, testdubblar | `BidRules`, `WinnerRules`, `AuctionStatusRules`, `AuctionRules`, `AuctionListService` |
| Integrationstester | Repositoryn och SQL-filerna mot en riktig testdatabas | xUnit, MySQL | `AuctionRepositoryTests`, `CategoriesSqlTests` |
| API-tester | Hela anropet via HTTP, med statuskod och svar | xUnit, `WebApplicationFactory` | `BidTests`, `CreateAuctionTests`, `AdminTests`, `LoginTests`, `RegistrationTests`, `AccessTests` |
| Manuella och explorativa tester | Hitta fel innan vi skriver kod | Postman | D01–D15 i Darias testlogg |
| Regressionstester | Att rättade fel inte kommer tillbaka | Postman och de automatiska testerna | D16–D18, D37–D43 |

## 3. Testmetoder
- **TDD:** först ett test som är rött, sedan kod som gör det grönt. Röd och grön commit syns i historiken.
- **Karakteriseringstester:** när koden redan finns skriver vi testet efteråt. Då visar vi att testet kan bli rött genom en avsiktlig feländring i koden, så att vi vet att testet verkligen testar något.
- **Gränsvärden:** vi testar precis vid gränsen och precis utanför, till exempel 24,99 / 25 kr (B5), 129,99 / 130 kr (B7) och exakt sluttiden (S4).
- **Ekvivalensklasser:** ett värde per grupp räcker, till exempel 0 och -5 för B4.
- **Fast tid:** "nu" skickas in i reglerna, så att testerna inte beror på klockan.
- **Testdubblar:** `FakeAuctionReader` och `FixedTimeProvider` ersätter databasen och klockan i enhetstesterna.
- **Förväntat resultat kommer alltid från `auktionsregler.md`.** Om testet och regeln inte stämmer kollar vi först om testet är fel (se D08 och D19).

## 4. Testmiljö
- Lokalt: .NET 10 och MySQL 8.0. Integrationstesterna körs mot en egen databas, `simple_auctions_test`. `TestDatabase.Reset()` tömmer tabellerna med `DELETE` och kör `seed.sql`. API-testerna återställer inte databasen.
- Seed-data: fyra användare (seller, buyer, buyer2, admin) och sju auktioner med olika status.
- CI: GitHub Actions bygger och kör alla tester vid varje push och PR mot `dev` och `main`, med MySQL 8.0 som skolans server.
- Deploy: vid merge till `main` körs testerna först. Sedan pushas Docker-imagerna till GHCR, och i skolans databas `user11` körs `script.sql` (utan `CREATE DATABASE` och `USE`) och `categories.sql`. Seed körs inte i produktion, eftersom den har testanvändare med kända lösenord.

## 5. Kriterier
**Ett test är godkänt** när faktiskt resultat (statuskod och meddelande) är samma som förväntat enligt reglerna.

**En PR får mergas** när:
- CI är grön
- en annan i gruppen har granskat och godkänt den
- testerna och testloggen är uppdaterade

## 6. Ansvar
| Person | Ansvarsområde |
| --- | --- |
| Daria | Bud (B1–B10), status (S1–S5), vinnare och aktuellt pris (V1–V5), testplan |
| Lisette | Auktioner (A1–A9), lista och filter (F1–F8), egna auktioner (E1–E7), databasen |
| Kim | Användare och admin (U1–U9), API-tester, CI/CD och deploy |

Alla testar manuellt och skriver i sin egen testlogg. Vi granskar varandras PR:er.

## 7. Spårbarhet
Varje regel går att följa från regel till test till logg. Exempel:

| Regel | Testlogg | Enhetstest | API-test | Regression |
| --- | --- | --- | --- | --- |
| B2 | D14 | `BidRulesTests` | `BidTests` | D38 |
| B3 | D02 | `BidRulesTests` | `BidTests` | D37 |
| B6/B7 | D24, D25 | `BidRulesTests` | `BidTests` | D39, D42 |
| B8 | D22 | `BidRulesTests` | `BidTests` | D41 |
| A3 | L37–L39 | `AuctionRulesTests` | `CreateAuctionTests` | K27 |

## 8. Kvarvarande risker
| Risk | Varför | Vad vi gör |
| --- | --- | --- |
| Tom eller fel JSON ger 500 i stället för 400 | Felet finns i hela API:et (D01, D09) | Inte rättat. Tas upp som känd brist. |
| Två bud samtidigt kan båda godkännas (B10) | Kontroll och insättning sker inte i en transaktion | Inte rättat. Svårt att testa manuellt. |
| Seed har en admin med känt lösenord | Lösenordet syns på GitHub | Seed körs inte i produktion. |
| Sessioner sparas i minnet | Alla loggas ut när API:et startas om | Accepterat för det här projektet. |
| Seed-tiderna är relativa | Statusen ändras med tiden | Återställ databasen före manuella tester. |
| Testerna kan tömma produktionsdatabasen | `Reset()` tillåts när `CI=true`, och GitHub Actions sätter det alltid | Produktionsuppgifterna finns bara i `migrate`-jobbet, aldrig i teststeget. |
| Schemaändringar når inte produktion | `CREATE TABLE IF NOT EXISTS` lägger inte till nya kolumner | Ändringar i `user11` görs för hand. |
| MySQL 8.0 är utfasad | Skolans server kör 8.0, som inte längre får uppdateringar | Vi följer servern, och CI kör samma version (#53). |
| API-testerna beror på seed-datan | De återställer inte databasen, och testet som ger 201 lägger till auktioner | Testdata har prefixet `API-test:`. |
| Deployen beror på skolans server | Svarar den inte blir `migrate` röd | Provkör med Run workflow i god tid före demon. |

## 9. Avvikelser
En avvikelse är när API:et inte gör det som `auktionsregler.md` säger. Tabellen samlar avvikelserna från testloggarna. Hela beskrivningen finns på loggraden i kolumnen "Hittad i", och omtestet visar att rättningen fungerar.

| Id | Regel | Avvikelse | Hittad i | Status | Omtest |
| --- | --- | --- | --- | --- | --- |
| AV1 | Alla | Tom eller ogiltig JSON ger 500 i stället för 400 | D01, D09, D11 | Kvar, se avsnitt 8 | – |
| AV2 | B4 | Bud på 0 kr och negativa belopp sparas (201) | D04, D05, K01, K02 | Rättad i #7 | D16, D17 |
| AV3 | B3 | Säljaren kan buda på sin egen auktion (201) | D02 | Rättad i #40 | D37 |
| AV4 | B2, S4, V1 | Bud efter sluttiden sparas och kan bli vinnande bud | D14, D15 | Rättad i #40 | D38 |
| AV5 | B6, B7 | Bud som är lägre än, lika med eller för lite över högsta budet godkänns | D07, D13, D24, D25 | Rättad i #40 | D39 |
| AV6 | B8 | Den som leder kan höja sitt eget bud | D22 | Rättad i #40 | D41 |
| AV7 | B8 | Felmeddelandet var kortare än texten i reglerna | D35 | Rättad i #42 | Enhetstesterna |
| AV8 | U1, U8 | Registrering ger 500 efter det nya schemat, eftersom `username` inte sparas | K16 | Rättad i #29 | K21 |
| AV9 | A3 | Startpris under 25 kr sparas, eftersom endpointen inte använder regeln | L43 | Rättad | L44 |
| AV10 | A2 | Auktion utan beskrivning ger 500 i stället för 400 | L49 | Rättad | L53 |
| AV11 | A6 | Kategori som inte finns ger 500 i stället för 400 | L50 | Rättad | L54 |
| AV12 | F2, F4–F7 | Listan ignorerar filter och sortering. Ogiltig status ger 200 med alla auktioner | L61, L62 | Rättad | L63, L64 |
| AV13 | A4, A5 | Tiderna kontrolleras inte: 5 minuter, 60 dagar, starttid i går och sluttid före starttid sparas | L74–L77 | Rättad | L79–L82 |
| AV14 | A1 | Fel namn ger ett gemensamt meddelande om namn och sluttid, så det går inte att se vad som är fel | L100, L101 | Rättad | L104, L105 |
| AV15 | B4 | Maxbeloppet 10 000 000 kr kontrolleras inte. Ett bud på 20 000 000 kr sparas | L113 | Rättad i #83 | D44, L116 |
| AV16 | B10 | Två samtidiga bud kan båda godkännas, eftersom kontroll och insättning inte sker i en transaktion | Genomläsning av koden, `auktionsregler.md` avsnitt 11 | Kvar, se avsnitt 8 | – |

Följande underkända rader i loggarna räknas inte som avvikelser:
- **Fel i miljön eller testuppställningen:** L03, L07, L12, L13, L24 och L40. Felet låg i konton, kommandon, konfiguration eller samtidiga tester, inte i API:ets regler. Felen är rättade och omtestade i loggen.
- **Nuläget före TDD:** L91–L94. Endpointen fanns inte än, så de röda resultaten var väntade. Omtest i L96–L99.
- **Fel i förväntan:** D08. Maxbeloppet 25 kr var inte bestämt av gruppen (se avsnitt 3).
