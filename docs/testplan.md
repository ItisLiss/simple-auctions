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
| Maxbeloppet i B4 (10 000 000 kr) kontrolleras inte | `BidRules.Validate` kontrollerar bara att beloppet är större än 0 och har högst två decimaler. Ett bud på 20 000 000 kr gav 201 (L113) | Inte rättat. Tas upp som känd brist. |
| Mycket stora bud kan ge 500 i stället för 400 (B4) | Kolumnen `amount` är `DECIMAL(12,2)`. Ett belopp över 9 999 999 999,99 ger troligen ett databasfel. Hänger ihop med att maxbeloppet inte kontrolleras | Inte testat. Försvinner när maxbeloppet kontrolleras. |
| Två bud samtidigt kan båda godkännas (B10) | Kontroll och insättning sker inte i en transaktion | Inte rättat. Svårt att testa manuellt. |
| Seed har en admin med känt lösenord | Lösenordet syns på GitHub | Seed körs inte i produktion. |
| Sessioner sparas i minnet | Alla loggas ut när API:et startas om | Accepterat för det här projektet. |
| Seed-tiderna är relativa | Statusen ändras med tiden | Återställ databasen före manuella tester. |
| Testerna kan tömma produktionsdatabasen | `Reset()` tillåts när `CI=true`, och GitHub Actions sätter det alltid | Produktionsuppgifterna finns bara i `migrate`-jobbet, aldrig i teststeget. |
| Schemaändringar når inte produktion | `CREATE TABLE IF NOT EXISTS` lägger inte till nya kolumner | Ändringar i `user11` görs för hand. |
| MySQL 8.0 är utfasad | Skolans server kör 8.0, som inte längre får uppdateringar | Vi följer servern, och CI kör samma version (#53). |
| API-testerna beror på seed-datan | De återställer inte databasen, och testet som ger 201 lägger till auktioner | Testdata har prefixet `API-test:`. |
| Deployen beror på skolans server | Svarar den inte blir `migrate` röd | Provkör med Run workflow i god tid före demon. |