package csdev;

import java.io.Serializable;

/**
 * <p>MessageSeatsResult class
 * @author Sergey Gutnikov
 * @version 1.0
 */
public class MessageSeatsResult extends MessageResult implements Serializable {

	private static final long serialVersionUID = 1L;

	public String[] dates = null;
	public int[][] freeSeats = null;
	
	public MessageSeatsResult( String errorMessage ) {
		super( Protocol.CMD_SEATS, errorMessage );
	}

	public MessageSeatsResult( String[] dates, int[][] freeSeats ) { 
		super( Protocol.CMD_SEATS );
		this.dates = dates;
		this.freeSeats = freeSeats;
	}
}