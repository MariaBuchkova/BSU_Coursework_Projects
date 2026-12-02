package csdev.client;

import java.io.IOException;
import java.io.ObjectInputStream;
import java.io.ObjectOutputStream;
import java.net.InetAddress;
import java.net.Socket;
import java.util.Scanner;
import java.util.TreeMap;

import csdev.*;


/**
 * <p>Main class of client application
 * <p>Realized in console 
 * <br>Use arguments: [host]
 * @author Sergey Gutnikov
 * @version 1.0
 */
public class ClientMain {
	public static void main(String[] args)  {
		if (args.length > 1) {
			System.out.println(	"Invalid number of arguments\n" + "Use: [host]" );
			waitKeyToStop();
			return;
		}
		try ( Socket sock = ( args.length == 0 ? 
				new Socket( InetAddress.getLocalHost(), Protocol.PORT ):
				new Socket( args[0], Protocol.PORT ) )) { 		
			System.out.println("initialized");
			session(sock);
		} catch ( Exception e) {
			System.out.println(e);
		} finally {
			System.out.println("bye...");
		}
	}
	
	static void waitKeyToStop() {
		System.out.println("Press a key to stop...");
		try {
			System.in.read();
		} catch (IOException e) {
		}
	}
	
	static class Session {
		boolean connected = false;
	}
	static void session(Socket s) {
		try ( Scanner in = new Scanner(System.in);
			  ObjectInputStream is = new ObjectInputStream(s.getInputStream());
			  ObjectOutputStream os = new ObjectOutputStream(s.getOutputStream())) {
			Session ses = new Session();
			if ( openSession( ses, is, os, in )) { 
				try {
					while (true) {
						Message msg = getCommand(ses, in, is, os);
						if (! processCommand(ses, msg, is, os)) {
							break;
						}				
					}			
				} finally {
					closeSession(ses, os);
				}
			}
		} catch ( Exception e) {
			System.out.println(e);
		}
	}
	
	static boolean openSession(Session ses, ObjectInputStream is, ObjectOutputStream os, Scanner in) 
			throws IOException, ClassNotFoundException {
		os.writeObject( new MessageConnect());
		MessageConnectResult msg = (MessageConnectResult) is.readObject();
		if (msg.Error()== false ) {
			System.out.println("connected");
			ses.connected = true;
			return true;
		}
		System.out.println("Unable to connect: "+ msg.getErrorMessage());
		System.out.println("Press <Enter> to continue...");
		if( in.hasNextLine())
			in.nextLine();
		return false;
	}
	
	static void closeSession(Session ses, ObjectOutputStream os) throws IOException {
		if ( ses.connected ) {
			ses.connected = false;
			os.writeObject(new MessageDisconnect());
		}
	}

	static Message getCommand(Session ses, Scanner in, ObjectInputStream is, ObjectOutputStream os) 
			throws IOException, ClassNotFoundException {	
		while (true) {
			printPrompt();
			if (in.hasNextLine()== false)
				break;
			String str = in.nextLine();
			byte cmd = translateCmd(str);
			switch ( cmd ) {
				case -1:
					return null;
				case Protocol.CMD_SEATS:
					return new MessageSeats();
				case Protocol.CMD_BOOK:
					MessageBook book = inputBook(in, is, os);
					if ( book == null )
						continue;
					return book;
				case 0:
					continue;
				default: 
					System.out.println("Unknow command!");
					continue;
			}
		}
		return null;
	}
	
	static MessageBook inputBook(Scanner in, ObjectInputStream is, ObjectOutputStream os) 
			throws IOException, ClassNotFoundException {
		try {
			System.out.println("Enter date (yyyy-MM-dd):");
			String date = in.nextLine().trim();
			System.out.println("Enter number of tickets:");
			int count = Integer.parseInt( in.nextLine().trim() );
			System.out.println("Enter seats (space separated):");
			String[] parts = in.nextLine().trim().split("\\s+");
			int[] seats = new int[ parts.length ];
			for ( int i = 0; i < parts.length; i++ ) {
				seats[i] = Integer.parseInt( parts[i] );
			}

			os.writeObject( new MessageSeats() );
			MessageSeatsResult r = (MessageSeatsResult) is.readObject();
			String err = checkFree( r, date, count, seats );
			if ( err != null ) {
				System.out.println( err );
				return null;
			}
			System.out.println("Enter full name:");
			String name = in.nextLine().trim();
			System.out.println("Enter phone:");
			String phone = in.nextLine().trim();
			return new MessageBook(count, name, phone, date, seats);
		} catch ( NumberFormatException e ) {
			System.out.println("Invalid number!");
			return null;
		}
	}
	
	static String checkFree( MessageSeatsResult r, String date, int count, int[] seats ) {
		if ( r.Error() ) {
			return r.getErrorMessage();
		}
		int d = java.util.Arrays.asList( r.dates ).indexOf( date );
		if ( d < 0 ) {
			return "No performance on " + date;
		}
		if ( count != seats.length ) {
			return "Number of seats does not match number of tickets";
		}
		for ( int s : seats ) {
			boolean free = false;
			for ( int f : r.freeSeats[d] ) {
				if ( f == s ) free = true;
			}
			if ( !free ) {
				return "Seat " + s + " is not free";
			}
		}
		return null;
	}
	
	static TreeMap<String,Byte> commands = new TreeMap<String,Byte>();
	static {
		commands.put("q", Byte.valueOf((byte) -1));
		commands.put("quit", Byte.valueOf((byte) -1));
		commands.put("s", Byte.valueOf(Protocol.CMD_SEATS));
		commands.put("seats", Byte.valueOf(Protocol.CMD_SEATS));
		commands.put("b", Byte.valueOf(Protocol.CMD_BOOK));
		commands.put("book", Byte.valueOf(Protocol.CMD_BOOK));
	}
	
	static byte translateCmd(String str) {
		str = str.trim();
		Byte r = commands.get(str);
		return (r == null ? 0 : r.byteValue());
	}
	
	static void printPrompt() {
		System.out.println();
		System.out.println("quit - q");
		System.out.println("seats - s");
		System.out.println("book - b");
		System.out.println("Enter command:");
	}
	
	static boolean processCommand(Session ses, Message msg, 
			                      ObjectInputStream is, ObjectOutputStream os) 
            throws IOException, ClassNotFoundException {
		if ( msg != null )
		{
			os.writeObject(msg);
			MessageResult res = (MessageResult) is.readObject();
			if ( res.Error()) {
				System.out.println(res.getErrorMessage());
			} else {
				switch (res.getID()) {
					case Protocol.CMD_SEATS:
						printSeats(( MessageSeatsResult ) res);
						break;
					case Protocol.CMD_BOOK:
						System.out.println("Booking confirmed...");
						break;
					default:
						assert(false);
						break;
				}
			}
			return true;
		}
		return false;
	}
	
	static void printSeats(MessageSeatsResult m) {
		if ( m.dates != null ) {
			System.out.println("Free seats {");
			for (int i = 0; i < m.dates.length; i++) {
				StringBuilder sb = new StringBuilder();
				for (int s : m.freeSeats[i]) {
					sb.append(s).append(' ');
				}
				System.out.println("\t" + m.dates[i] + ": " + sb.toString().trim());
			}	
			System.out.println("}");
		}
	}
}