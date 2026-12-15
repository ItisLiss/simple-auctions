-- Kategorierna (A6) för produktionsdatabasen. Körs vid varje deploy, efter script.sql,
-- i stället för seed.sql, som har testanvändare med kända lösenord.
-- INSERT IGNORE hoppar över kategorier som redan finns, så filen tål att köras om.
-- Samma id och namn som i seed.sql, så att tester och produktion har samma kategorier.
INSERT IGNORE INTO categories (id, name) VALUES
    (1, 'Clothing'),
    (2, 'Accessories'),
    (3, 'Furniture'),
    (4, 'Electronics'),
    (5, 'Other');
