FROM mysql:8.4
ENV MYSQL_DATABASE=simple_auctions
COPY script.sql /docker-entrypoint-initdb.d/01-script.sql
COPY seed.sql /docker-entrypoint-initdb.d/02-seed.sql
