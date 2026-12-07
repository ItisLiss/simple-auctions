-- Testdata. Körs efter script.sql mot en tom databas.
-- Skriptet har ingen USE-rad, så det kan köras mot både simple_auctions och simple_auctions_test.
-- Välj databasen först, t.ex. USE simple_auctions_test; eller i SQL-klienten.

-- Kategorier (A6). Fasta id:n så att tester kan hänvisa till dem.
INSERT INTO categories (id, name) VALUES
    (1, 'Clothing'),
    (2, 'Accessories'),
    (3, 'Furniture'),
    (4, 'Electronics'),
    (5, 'Other');

-- Testanvändare (U1, U4, U8). Alla har lösenordet DemoPassword123!
-- Hasharna är skapade med Database/hash-password.cs, i samma format som API:et använder.
INSERT INTO users (id, email, username, password_hash, is_admin) VALUES
    (1, 'seller@example.test', 'seller', 'AQAAAAIAAYagAAAAEP9gaYUcIgBWi72jbai1Nr6V+WuPoqxwjRKv0yDFH8eDzaUI9IPi2rAiRxMN7ZMYlA==', FALSE),
    (2, 'buyer@example.test', 'buyer', 'AQAAAAIAAYagAAAAEITA9zqF3Yi+XXOCgUd5PNi8D5pRjclKORaAEMo866YPK6ZLZx0MVH+MiKYWRta1Mw==', FALSE),
    (3, 'buyer2@example.test', 'buyer2', 'AQAAAAIAAYagAAAAEDczZxDrVZy7i14V1Jqpf1KQrBviaLu6Mv/6Lm3oew+65icYf7OGwO+7SvZxmD7LHw==', FALSE),
    (4, 'admin@example.test', 'admin', 'AQAAAAIAAYagAAAAEPIoHz19JhcpdDIw4TDnhWrlq9BwgvRAbPyAAvuJLqykVlyHOrhKrLfOA3ukTHi4HQ==', TRUE);

-- Auktioner, en eller flera i varje status (S1-S5). Säljare är seller (id 1).
-- Tiderna är relativa till när seed körs, så att statusen alltid stämmer.
-- UTC_TIMESTAMP och inte NOW(), eftersom tiderna lagras i UTC (A8) och NOW() ger serverns lokala tid.
INSERT INTO auctions (id, name, description, start_price, start_time, end_time, cancelled_at, seller_id, category_id) VALUES
    -- Pågående, flera bud, buyer leder (S2, U7)
    (1, 'Jacket', 'Black winter jacket, size M. Found on bus 4.', 100.00,
        UTC_TIMESTAMP(6) - INTERVAL 1 DAY, UTC_TIMESTAMP(6) + INTERVAL 7 DAY, NULL, 1, 1),
    -- Ej påbörjad (S1)
    (2, 'Headphones', 'Wireless headphones with case. Found on the commuter train.', 250.00,
        UTC_TIMESTAMP(6) + INTERVAL 1 DAY, UTC_TIMESTAMP(6) + INTERVAL 8 DAY, NULL, 1, 4),
    -- Avslutad, buyer vann (S3, V1, V2)
    (3, 'Urn', 'Ceramic urn, empty. Found at the central station.', 50.00,
        UTC_TIMESTAMP(6) - INTERVAL 10 DAY, UTC_TIMESTAMP(6) - INTERVAL 3 DAY, NULL, 1, 5),
    -- Avslutad, buyer2 vann och buyer vann inte. Startpris exakt 25 kr (A3, B5)
    (4, 'Christmas tree', 'Artificial christmas tree, 150 cm. Found on tram 7.', 25.00,
        UTC_TIMESTAMP(6) - INTERVAL 10 DAY, UTC_TIMESTAMP(6) - INTERVAL 2 DAY, NULL, 1, 5),
    -- Avbruten med bud, ingen vinnare (S5, V4)
    (5, 'Watch', 'Silver wristwatch. Found on bus 12.', 300.00,
        UTC_TIMESTAMP(6) - INTERVAL 2 DAY, UTC_TIMESTAMP(6) + INTERVAL 5 DAY, UTC_TIMESTAMP(6) - INTERVAL 1 HOUR, 1, 2),
    -- Avslutad utan bud, ingen vinnare (V3)
    (6, 'Deck chair', 'Folding deck chair. Found on the ferry.', 75.00,
        UTC_TIMESTAMP(6) - INTERVAL 8 DAY, UTC_TIMESTAMP(6) - INTERVAL 1 DAY, NULL, 1, 3),
    -- Pågående utan bud, startpris 25 kr, för tester av första budet (B5)
    (7, 'Book', 'Paperback novel in English. Found on the metro.', 25.00,
        UTC_TIMESTAMP(6) - INTERVAL 1 HOUR, UTC_TIMESTAMP(6) + INTERVAL 3 DAY, NULL, 1, 5);

-- Bud. buyer = 2, buyer2 = 3. Följer reglerna: första budet minst startpris (B5),
-- sedan minst högsta bud + 10 kr (B6, B7), ledaren höjer inte sitt eget bud (B8),
-- säljaren budar inte (B3) och alla bud ligger mellan starttid och sluttid (B2).
INSERT INTO bids (id, amount, time, buyer_id, auction_id) VALUES
    -- Jacket: buyer bjuder två gånger, ska visas en gång med 120 i Mina bud (U7)
    (1, 100.00, UTC_TIMESTAMP(6) - INTERVAL 20 HOUR, 2, 1),
    (2, 110.00, UTC_TIMESTAMP(6) - INTERVAL 10 HOUR, 3, 1),
    (3, 120.00, UTC_TIMESTAMP(6) - INTERVAL 2 HOUR, 2, 1),
    -- Urn: buyer vinner med 70
    (4, 50.00, UTC_TIMESTAMP(6) - INTERVAL 9 DAY, 2, 3),
    (5, 60.00, UTC_TIMESTAMP(6) - INTERVAL 8 DAY, 3, 3),
    (6, 70.00, UTC_TIMESTAMP(6) - INTERVAL 5 DAY, 2, 3),
    -- Christmas tree: första budet exakt startpriset, buyer2 vinner med 35
    (7, 25.00, UTC_TIMESTAMP(6) - INTERVAL 9 DAY, 2, 4),
    (8, 35.00, UTC_TIMESTAMP(6) - INTERVAL 4 DAY, 3, 4),
    -- Watch: buyer har högsta budet, men auktionen avbröts
    (9, 300.00, UTC_TIMESTAMP(6) - INTERVAL 1 DAY, 2, 5);
