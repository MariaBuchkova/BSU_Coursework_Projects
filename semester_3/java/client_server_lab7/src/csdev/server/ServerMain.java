package csdev.server;

import java.io.IOException;
import java.io.ObjectInputStream;
import java.io.ObjectOutputStream;
import java.net.InetAddress;
import java.net.ServerSocket;
import java.net.Socket;
import java.net.SocketException;
import java.net.SocketTimeoutException;
import java.time.LocalDate;
import java.util.ArrayList;
import java.util.Scanner;
import java.util.TreeMap;

import csdev.*;

/*
Бронирование билетов на спектакль. Сервер ведёт журнал свободных мест на неделю вперёд.
Подключившемуся клиенту предлагается выбрать дату и место из незанятых. Клиент сообщает на сервер
свои данные (количество билетов, ФИО, телефон, выбранные места и дату спектакля), - в ответ сервер
подтверждает бронирование мест за клиентом.
*/

/**
 * <p>Main class of server application
 * <p>Realized in console 
 * @author Sergey Gutnikov
 * @version 1.0
 */
public class ServerMain {
	
	private static int MAX_USERS = 100;

	public static void main(String[] args) {

		try ( ServerSocket serv = new ServerSocket( Protocol.PORT  )) {
			System.err.println("initialized");
			ServerStopThread tester = new ServerStopThread();
			tester.start();
			while (true) {
				Socket sock = accept( serv );
				if ( sock != null ) {
					if ( ServerMain.getNumUsers() < ServerMain.MAX_USERS )
					{
						System.err.println( sock.getInetAddress().getHostName() + " connected" );
						ServerThread server = new ServerThread(sock);
						server.start();
					}
					else
					{
						System.err.println( sock.getInetAddress().getHostName() + " connection rejected" );
						sock.close();
					}
				} 
				if ( ServerMain.getStopFlag() ) {
					break;
				}
			}
		} catch (IOException e) {
			System.err.println(e);
		} finally {
			stopAllUsers();
			System.err.println("stopped");	
		}
		try {
			Thread.sleep(1000);
		} catch (InterruptedException e) {		
		}
	}
	
	public static Socket accept( ServerSocket serv ) {	
		assert( serv != null );
		try {
			serv.setSoTimeout( 1000 );
			Socket sock = serv.accept();
			return sock;
		} catch (SocketException e) {
		} catch (IOException e) {
		}		
		return null;
	}
	
	private static void stopAllUsers() {
		ServerThread[] ths = getUsers();
		for (ServerThread ut : ths ) {
			ut.disconnect();
		}
	}
	
	private static Object syncFlags = new Object();
	private static boolean stopFlag = false;
	public static boolean getStopFlag() {
		synchronized ( ServerMain.syncFlags ) {
			return stopFlag;
		}
	}
	public static void setStopFlag( boolean value ) {
		synchronized ( ServerMain.syncFlags ) {
			stopFlag = value;
		}
	}
	
	private static Object syncUsers = new Object();
	private static ArrayList<ServerThread> users = 
			new ArrayList<ServerThread> ();
	
	public static void registerUser( ServerThread user ) {
		synchronized (ServerMain.syncUsers) {
			if ( !ServerMain.users.contains( user )) {
				ServerMain.users.add( user );
			}
		}		
	}

	public static void unregisterUser( ServerThread user ) {
		synchronized (ServerMain.syncUsers) {
			ServerMain.users.remove( user );
		}		
	}
	
	public static ServerThread[] getUsers() {
		synchronized (ServerMain.syncUsers) {
			return ServerMain.users.toArray( new ServerThread[0] );
		}		
	}
	
	public static int getNumUsers() {
		synchronized (ServerMain.syncUsers) {
			return ServerMain.users.size();
		}		
	}
	
	// Journal of free seats: date (yyyy-MM-dd) -> seats (true - booked), for a week ahead
	private static final int DAYS  = 7;
	private static final int SEATS = 20;
	private static Object syncJournal = new Object();
	private static TreeMap<String, boolean[]> journal = new TreeMap<String, boolean[]> ();
	static {
		LocalDate today = LocalDate.now();
		for ( int i = 0; i < DAYS; i++ ) {
			journal.put( today.plusDays( i ).toString(), new boolean[ SEATS + 1 ] );
		}
	}
	
	public static MessageSeatsResult getFreeSeats() {
		synchronized (ServerMain.syncJournal) {
			String[] dates = journal.keySet().toArray( new String[0] );
			int[][] free = new int[ dates.length ][];
			for ( int i = 0; i < dates.length; i++ ) {
				boolean[] booked = journal.get( dates[i] );
				ArrayList<Integer> list = new ArrayList<Integer> ();
				for ( int s = 1; s <= SEATS; s++ ) {
					if ( !booked[s] ) {
						list.add( s );
					}
				}
				free[i] = new int[ list.size() ];
				for ( int k = 0; k < free[i].length; k++ ) {
					free[i][k] = list.get( k );
				}
			}
			return new MessageSeatsResult( dates, free );
		}
	}
	
	// returns null if OK, otherwise error message
	public static String book( MessageBook msg ) {
		synchronized (ServerMain.syncJournal) {
			boolean[] booked = journal.get( msg.date );
			if ( booked == null ) {
				return "No performance on " + msg.date;
			}
			if ( msg.seats == null || msg.seats.length == 0 || msg.seats.length != msg.count ) {
				return "Number of seats does not match number of tickets";
			}
			for ( int i = 0; i < msg.seats.length; i++ ) {
				int s = msg.seats[i];
				if ( s < 1 || s > SEATS ) {
					return "Seat " + s + " does not exist";
				}
				for ( int j = 0; j < i; j++ ) {
					if ( msg.seats[j] == s ) {
						return "Seat " + s + " is repeated";
					}
				}
				if ( booked[s] ) {
					return "Seat " + s + " is already booked";
				}
			}
			for ( int s : msg.seats ) {
				booked[s] = true;
			}
			System.err.println( "Booked: " + msg.fullName + ", " + msg.phone + ", " 
					+ msg.date + ", seats " + java.util.Arrays.toString( msg.seats ));
			return null;
		}
	}
}

class ServerStopThread extends CommandThread {
	
	static final String cmd  = "q";
	static final String cmdL = "quit";
	
	Scanner fin; 
	
	public ServerStopThread() {		
		fin = new Scanner( System.in );
		ServerMain.setStopFlag( false );
		putHandler( cmd, cmdL, new CmdHandler() {
			@Override
			public boolean onCommand(int[] errorCode) {	return onCmdQuit(); }				
		});
		this.setDaemon(true);
		System.err.println( "Enter \'" + cmd + "\' or \'" + cmdL + "\' to stop server\n" );
	}
	
	public void run() {
		
		while (true) {			
			try {
				Thread.sleep( 1000 );
			} catch (InterruptedException e) {
				break;
			}
			if ( fin.hasNextLine()== false )
				continue;
			String str = fin.nextLine();
			if ( command( str )) {
				break;
			}
		}
	}
	
	public boolean onCmdQuit() {
		System.err.print("stop server...");
		fin.close();
		ServerMain.setStopFlag( true );
		return true;
	}
}

class ServerThread extends Thread {
	
	private Socket              sock;
	private ObjectOutputStream 	os;
	private ObjectInputStream 	is;
	private InetAddress 		addr;
	
	public ServerThread(Socket s) throws IOException {
		sock = s;
		s.setSoTimeout(1000);
		os = new ObjectOutputStream( s.getOutputStream() );
		is = new ObjectInputStream( s.getInputStream());
		addr = s.getInetAddress();
		this.setDaemon(true);
	}
	
	public void run() {
		try {
			while ( true ) {
				Message msg = null;
				try {
					msg = ( Message ) is.readObject();
				} catch (SocketTimeoutException e) {
				} catch (ClassNotFoundException e) {
				}
				if (msg != null) switch ( msg.getID() ) {
			
					case Protocol.CMD_CONNECT:
						if ( !connect( (MessageConnect) msg )) 
							return;
						break;
						
					case Protocol.CMD_DISCONNECT:
						return;
						
					case Protocol.CMD_SEATS:
						seats(( MessageSeats ) msg);
						break;
						
					case Protocol.CMD_BOOK:
						book(( MessageBook ) msg );
						break;					
				}
			}	
		} catch (IOException e) {
			System.err.print("Disconnect...");
		} finally {
			disconnect();
		}
	}
	
	boolean connect( MessageConnect msg ) throws IOException {
		
		ServerMain.registerUser( this );
		os.writeObject( new MessageConnectResult());
		return true;
	}
	
	void seats( MessageSeats msg ) throws IOException {
		
		os.writeObject( ServerMain.getFreeSeats());
	}
	
	void book( MessageBook msg ) throws IOException {
		
		String err = ServerMain.book( msg );
		if ( err == null )
			os.writeObject( new MessageBookResult());
		else
			os.writeObject( new MessageBookResult( err ));
	}
	
	private boolean disconnected = false;
	public void disconnect() {
		if ( ! disconnected )
		try {			
			System.err.println( addr.getHostName() + " disconnected" );
			ServerMain.unregisterUser( this );
			os.close();
			is.close();
			sock.close();
		} catch (IOException e) {
			e.printStackTrace();
		} finally {
			this.interrupt();
			disconnected = true;
		}
	}
}