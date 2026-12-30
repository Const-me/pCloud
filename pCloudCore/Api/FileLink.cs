namespace PCloud;

/// <summary>Download link to fetch a specific file</summary>
public sealed class FileLink
{
	/// <summary>File length in bytes</summary>
	public long length { get; }

	/// <summary>Date and time when the link will expire</summary>
	public DateTime expires { get; }

	/// <summary>Construct HTTP URL to fetch the file</summary>
	public string makeUrl( int idx = 0, bool tls = true )
	{
		if( idx < 0 || idx >= hosts.Length )
			throw new ArgumentOutOfRangeException( "Server index is out of range" );

		string proto = tls ? "https" : "http";
		string host = hosts[ idx ];
		return $"{proto}://{host}{path}";
	}

	/// <summary>Servers that have the file</summary>
	public string[] hosts { get; }

	readonly string path;

	internal FileLink( Response response )
	{
		path = (string)response[ "path" ];
		expires = response.dict.getTimestamp( "expires" );
		length = response.dict.getLong( "size" );

		object[] hosts = (object[])response[ "hosts" ];
		int hostsCount = hosts.Length;
		if( 0 == hostsCount )
			throw new ApplicationException( "PCloud API server failed to supply hosts for that file" );

		this.hosts = new string[ hostsCount ];
		for( int i = 0; i < hostsCount; i++ )
			this.hosts[ i ] = (string)hosts[ i ];
	}
}