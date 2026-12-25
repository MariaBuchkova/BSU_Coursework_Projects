# parkingGui

Java GUI application (Swing) for the parking records database (task 7 -> task 10).

Structure follows the `guiFrame` example:

- `src/parking` - `ParkingRecord`, `Index`, `Buffer`, `Commands` (data, indexes, file storage with optional ZIP compression);
- `src/guiFrame/MainFrame.java` - main window: menu, table in the client area, status bar with hints, dialogs.

Run: open the folder as a NetBeans project, main class `guiFrame.MainFrame`
(or compile `src` with `javac` and run `java -cp . guiFrame.MainFrame` from the project folder).

Data file: `Parking.dat` + index `Parking.idx` (in the working folder; can be changed with File -> Open).

Record format: number (6-9 letters/digits), owner, start and end (`dd.MM.yyyy HH:mm`), tariff per hour.
Keys: Number, Owner, Time (parking duration in minutes).
