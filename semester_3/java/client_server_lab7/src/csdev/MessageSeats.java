package csdev;

import java.io.Serializable;

/**
 * <p>MessageSeats class: Get free seats for the week
 * @author Sergey Gutnikov
 * @version 1.0
 */
public class MessageSeats extends Message implements Serializable {

	private static final long serialVersionUID = 1L;

	public MessageSeats() {
		super( Protocol.CMD_SEATS );
	}
}