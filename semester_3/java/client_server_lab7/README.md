
### README 2 — client_server_lab7

# client_server_lab7

A Java client-server console application for booking theatre tickets using network sockets and multithreading.

## Task

Develop a client-server application for managing theatre ticket reservations.

The server maintains a journal of available seats for theatre performances over the next seven days. Clients can connect to the server, view available seats, and book tickets by providing the performance date, number of tickets, selected seats, full name, and phone number.

The application uses TCP sockets for communication and Java object serialization to exchange messages between the client and server.

## Features

- **Client-server connection** — clients connect to the server using a TCP socket.
- **View available seats (`seats`, `s`)** — retrieve and display available seats for all performance dates.
- **Book tickets (`book`, `b`)** — reserve selected seats for a specific performance.
- **Reservation validation** — check the requested date, ticket count, and seat availability before sending a booking request.
- **Server-side validation** — verify that seats exist, are not already booked, and are not repeated.
- **Multiple clients** — the server supports simultaneous connections using separate threads.
- **Disconnect (`quit`, `q`)** — close the client session or stop the server.

## How it works

The application consists of two main components: a client and a server.

The `ServerMain` class starts the server on port `8071` and maintains a journal of available seats. The journal contains seven performance dates, with twenty seats available for each date.

Each connected client is handled by a separate `ServerThread`. The server processes incoming messages and responds to client requests.

The `ClientMain` class provides a console interface for interacting with the server. After connecting, the client can request available seats or book tickets.

Communication is implemented using `Socket`, `ObjectInputStream`, and `ObjectOutputStream`. Messages are serialized Java objects defined in the `csdev` package.

The application uses several message classes:

- `MessageConnect` — establishes a client connection.
- `MessageDisconnect` — disconnects a client.
- `MessageSeats` — requests available seats.
- `MessageSeatsResult` — contains available dates and seats.
- `MessageBook` — sends a ticket booking request.
- `MessageBookResult` — returns the booking result.

The `Protocol` class defines command identifiers, result codes, and the server port.

Before booking, the client requests the current seat availability and checks whether the selected seats are free. The server performs its own validation and updates the journal if the booking is successful.