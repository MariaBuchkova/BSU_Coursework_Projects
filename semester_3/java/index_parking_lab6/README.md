# index_parking_lab6

A Java console application for managing parking records using file storage, indexing, sorting, searching, and data compression.

## Task

Develop a console application for storing and processing parking records. Each record contains a vehicle registration number, owner's name, parking start and end times, and hourly tariff.

The application stores records in a binary file and maintains indexes for searching by vehicle number, owner name, and parking duration.

The program supports adding, displaying, sorting, searching, and deleting parking records. It also provides an option to store records in compressed form.

## Features

- **Add records (`-a`)** — read parking records from standard input or a specified file and append them to the database.
- **Add compressed records (`-az`)** — append records using ZIP compression.
- **Display records (`-p`)** — print all stored records in their original order.
- **Sort records (`-ps`)** — display records sorted by vehicle number, owner name, or parking duration.
- **Reverse sorting (`-psr`)** — display records in reverse order.
- **Search (`-f`)** — find records by a specified key.
- **Range search (`-fr`, `-fl`)** — display records with keys greater or less than the specified key.
- **Delete records (`-dk`)** — remove records matching a specified key.
- **Clear database (`-d`)** — delete all stored records.

## How it works

The application uses the `ParkingRecord` class to represent individual parking records. Each record contains a vehicle number, owner's name, start and end timestamps, and an hourly tariff.

The `Index` class maintains three separate indexes:

- `numbers` — indexes records by vehicle registration number.
- `owners` — indexes records by owner's name.
- `times` — indexes records by parking duration in minutes.

The `Buffer` class handles serialization and deserialization of records. It stores records in a binary file using `RandomAccessFile` and supports both compressed and uncompressed formats.

The indexes are stored separately in a ZIP archive and use `TreeMap` and `Vector` collections to associate search keys with record positions.

When records are deleted, the application creates backup files and rebuilds the database and indexes without the removed records.