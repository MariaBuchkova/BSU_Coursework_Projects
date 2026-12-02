package csdev;

import java.io.Serializable;

/**
 * <p>MessageBook class: Booking request
 * @author Sergey Gutnikov
 * @version 1.0
 */
public class MessageBook extends Message implements Serializable {

	private static final long serialVersionUID = 1L;

	public int count;          // number of tickets
	public String fullName;
	public String phone;
	public String date;        // yyyy-MM-dd
	public int[] seats;

	public MessageBook( int count, String fullName, String phone, String date, int[] seats ) {
		super( Protocol.CMD_BOOK );
		this.count = count;
		this.fullName = fullName;
		this.phone = phone;
		this.date = date;
		this.seats = seats;
	}
}