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
