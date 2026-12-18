-- Kör med ett konto som får skapa databas/tabeller. Befintlig data raderas inte.
-- CREATE TABLE IF NOT EXISTS lägger inte till nya kolumner i tabeller som redan finns.
-- När schemat ändras: släpp databasen (DROP DATABASE simple_auctions;) och kör skriptet igen.
-- Deploy (migrate-jobbet i deploy.yml) tar bort raderna som börjar med CREATE DATABASE och USE
-- och kör resten mot skolans databas user11, där vi inte får skapa andra databaser.
-- Därför måste CREATE DATABASE och USE stå på var sin egen rad och inte delas upp på flera.
CREATE DATABASE IF NOT EXISTS simple_auctions CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE simple_auctions;

CREATE TABLE IF NOT EXISTS users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    email VARCHAR(254) NOT NULL UNIQUE,
    username VARCHAR(50) NOT NULL UNIQUE,
    password_hash VARCHAR(512) NOT NULL,
    is_admin BOOLEAN NOT NULL DEFAULT FALSE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS categories (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(100) NOT NULL UNIQUE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS auctions (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(200) NOT NULL,
    description VARCHAR(2000) NOT NULL,
    start_price DECIMAL(12,2) NOT NULL,
    start_time DATETIME(6) NOT NULL COMMENT 'UTC',
    end_time DATETIME(6) NOT NULL COMMENT 'UTC',
    cancelled_at DATETIME(6) NULL COMMENT 'UTC',
    seller_id INT NOT NULL,
    category_id INT NOT NULL,
    FOREIGN KEY (seller_id) REFERENCES users(id),
    FOREIGN KEY (category_id) REFERENCES categories(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS bids (
    id INT AUTO_INCREMENT PRIMARY KEY,
    amount DECIMAL(12,2) NOT NULL,
    time DATETIME(6) NOT NULL COMMENT 'UTC',
    buyer_id INT NOT NULL,
    auction_id INT NOT NULL,
    FOREIGN KEY (buyer_id) REFERENCES users(id),
    FOREIGN KEY (auction_id) REFERENCES auctions(id),
    INDEX auction_amount (auction_id, amount)
) ENGINE=InnoDB;
