package csdev;

import java.io.Serializable;

/**
 * <p>MessageBookResult class
 * @author Sergey Gutnikov
 * @version 1.0
 */
public class MessageBookResult extends MessageResult implements Serializable {

	private static final long serialVersionUID = 1L;

	public MessageBookResult( String errorMessage ) { 
		super( Protocol.CMD_BOOK, errorMessage );
	}

	public MessageBookResult() {
		super( Protocol.CMD_BOOK );
	}
}