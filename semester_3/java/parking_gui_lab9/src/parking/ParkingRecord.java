package parking;

import java.io.*;
import java.time.*;
import java.time.format.*;
import java.util.*;

public class ParkingRecord implements Serializable {
    // class release version:

    private static final long serialVersionUID = 1L;
    // areas with prompts:
    String number;
    public static final String P_NUMBER = "Number";
    String owner;
    public static final String P_OWNER = "Owner";
    LocalDateTime start;
    public static final String P_START = "Start";
    LocalDateTime end;
    public static final String P_END = "End";
    double tariff;
    public static final String P_TARIFF = "Tariff per hour";
    public static final String P_DURATION = "Duration";

    public static final String DATE_FORMAT = "dd.MM.yyyy HH:mm";
    static final DateTimeFormatter FMT = DateTimeFormatter.ofPattern(DATE_FORMAT);

    // validation methods:
    static boolean validNumber(String str) {
        if (str == null || str.length() < 6 || str.length() > 9) {
            return false;
        }
        for (int i = 0; i < str.length(); i++) {
            if (!Character.isLetterOrDigit(str.charAt(i))) {
                return false;
            }
        }
        return true;
    }

    static LocalDateTime parseDate(String str) throws IOException {
        try {
            return LocalDateTime.parse(str.trim(), FMT);
        } catch (DateTimeParseException | NullPointerException e) {
            throw new IOException("Invalid date: " + str);
        }
    }

    public long minutes() {
        return Duration.between(start, end).toMinutes();
    }

    public String minutesKey() {
        return String.format("%08d", minutes());
    }

    public static boolean nextRead(Scanner fin, PrintStream out) {
        return nextRead(P_NUMBER, fin, out);
    }

    static boolean nextRead(final String prompt, Scanner fin, PrintStream out) {
        out.print(prompt);
        out.print(": ");
        return fin.hasNextLine();
    }

    public static ParkingRecord read(Scanner fin, PrintStream out)
            throws IOException, NumberFormatException {
        ParkingRecord rec = new ParkingRecord();
        rec.number = fin.nextLine().trim().toUpperCase();
        if (validNumber(rec.number) == false) {
            throw new IOException("Invalid number: " + rec.number);
        }
        if (!nextRead(P_OWNER, fin, out)) {
            return null;
        }
        rec.owner = fin.nextLine().trim();
        if (rec.owner.isEmpty()) {
            throw new IOException("Invalid owner");
        }
        if (!nextRead(P_START, fin, out)) {
            return null;
        }
        rec.start = parseDate(fin.nextLine());
        if (!nextRead(P_END, fin, out)) {
            return null;
        }
        rec.end = parseDate(fin.nextLine());
        if (!rec.end.isAfter(rec.start)) {
            throw new IOException("End must be after start");
        }
        if (!nextRead(P_TARIFF, fin, out)) {
            return null;
        }
        rec.tariff = Double.parseDouble(fin.nextLine());
        if (rec.tariff < 0) {
            throw new IOException("Invalid tariff value");
        }
        return rec;
    }

    public ParkingRecord() {
    }

    public static final String AREA_DEL = "\n";

    @Override
    public String toString() {
        return number + AREA_DEL
                + owner + AREA_DEL
                + start.format(FMT) + AREA_DEL
                + end.format(FMT) + AREA_DEL
                + tariff + AREA_DEL
                + minutes() + " min";
    }

    public String getNumber() {
        return number;
    }

    public final void setNumber(String number) {
        if (number == null) {
            throw new IllegalArgumentException("Illegal number");
        }
        number = number.trim().toUpperCase();
        if (!validNumber(number)) {
            throw new IllegalArgumentException("Illegal number (6-9 letters or digits): " + number);
        }
        this.number = number;
    }

    public String getOwner() {
        return owner;
    }

    public final void setOwner(String owner) {
        if (owner == null || owner.trim().isEmpty()) {
            throw new IllegalArgumentException("Illegal owner");
        }
        this.owner = owner.trim();
    }

    public LocalDateTime getStart() {
        return start;
    }

    public final void setStart(String strStart) {
        try {
            this.start = parseDate(strStart);
        } catch (IOException e) {
            throw new IllegalArgumentException("Illegal start date (" + DATE_FORMAT + ")");
        }
    }

    public LocalDateTime getEnd() {
        return end;
    }

    public final void setEnd(String strEnd) {
        try {
            this.end = parseDate(strEnd);
        } catch (IOException e) {
            throw new IllegalArgumentException("Illegal end date (" + DATE_FORMAT + ")");
        }
    }

    public double getTariff() {
        return tariff;
    }

    public final void setTariff(String strTariff) {
        boolean isError = false;
        double t = 0;
        try {
            t = Double.parseDouble(strTariff.trim().replace(',', '.'));
        } catch (Error | Exception e) {
            isError = true;
        }
        if (isError || t < 0) {
            throw new IllegalArgumentException("Illegal tariff");
        }
        this.tariff = t;
    }

    /** Check dependencies between fields (call after all setters). */
    public void validate() {
        if (start == null || end == null || !end.isAfter(start)) {
            throw new IllegalArgumentException("End must be after start");
        }
    }
}
