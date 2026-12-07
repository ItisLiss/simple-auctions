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
