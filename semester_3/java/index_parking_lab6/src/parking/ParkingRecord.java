package parking;

import java.io.*;
import java.time.*;
import java.time.format.*;
import java.util.*;

public class ParkingRecord implements Serializable {
	private static final long serialVersionUID = 1L;

	String number;
	static final String P_number = "Number";
	String owner;
	static final String P_owner = "Owner";
	LocalDateTime start;
	static final String P_start = "Start (dd.MM.yyyy HH:mm)";
	LocalDateTime end;
	static final String P_end = "End (dd.MM.yyyy HH:mm)";
	double tariff;
	static final String P_tariff = "Tariff per hour";

	static final DateTimeFormatter FMT = DateTimeFormatter
			.ofPattern("dd.MM.yyyy HH:mm");

	static Boolean validNumber(String str) {
		if (str.length() < 6 || str.length() > 9) {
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
		} catch (DateTimeParseException e) {
			throw new IOException("Invalid date: " + str);
		}
	}

	long minutes() {
		return Duration.between(start, end).toMinutes();
	}

	String minutesKey() {
		return String.format("%08d", minutes());
	}

	public static boolean nextRead(Scanner fin, PrintStream out) {
		return nextRead(P_number, fin, out);
	}

	static boolean nextRead(final String prompt, Scanner fin, PrintStream out) {
		out.print(prompt);
		out.print(": ");
		return fin.hasNextLine();
	}

	public static ParkingRecord read(Scanner fin, PrintStream out)
			throws IOException, NumberFormatException {
		String str;
		ParkingRecord rec = new ParkingRecord();
		rec.number = fin.nextLine().trim().toUpperCase();
		if (ParkingRecord.validNumber(rec.number) == false) {
			throw new IOException("Invalid number: " + rec.number);
		}
		if (!nextRead(P_owner, fin, out)) {
			return null;
		}
		rec.owner = fin.nextLine().trim();
		if (rec.owner.isEmpty()) {
			throw new IOException("Invalid owner");
		}
		if (!nextRead(P_start, fin, out)) {
			return null;
		}
		rec.start = parseDate(fin.nextLine());
		if (!nextRead(P_end, fin, out)) {
			return null;
		}
		rec.end = parseDate(fin.nextLine());
		if (!rec.end.isAfter(rec.start)) {
			throw new IOException("End must be after start");
		}
		if (!nextRead(P_tariff, fin, out)) {
			return null;
		}
		str = fin.nextLine();
		rec.tariff = Double.parseDouble(str);
		if (rec.tariff < 0) {
			throw new IOException("Invalid tariff value");
		}
		return rec;
	}

	public ParkingRecord() {
	}

	public static final String areaDel = "\n";

	public String toString() {
		return new String(
			number + areaDel + 
			owner + areaDel + 
			start.format(FMT) + areaDel + 
			end.format(FMT) + areaDel + 
			tariff + areaDel +
			minutes() + " min"
			);
	}
}