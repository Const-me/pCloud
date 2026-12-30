namespace PCloud;

/// <summary>Checksums of a particular file</summary>
public sealed class Checksums
{
	/// <summary>MD5 checksum; returned only from US API servers.</summary>
	public byte[]? md5 { get; }
	/// <summary>SHA1 checksum</summary>
	public byte[] sha1 { get; }
	/// <summary>SHA256 checksum; returned in Europe only.</summary>
	public byte[]? sha256 { get; }
	/// <summary>File metadata</summary>
	public Metadata.FileInfo info { get; }

	internal Checksums( Response response )
	{
		md5 = extractBytes( response.dict, "md5", 16 );
		sha1 = extractBytes( response.dict, "sha1", 20 ) ?? throw new ApplicationException( "SHA1 checksum is missing" );
		sha256 = extractBytes( response.dict, "sha256", 32 );

		IReadOnlyDictionary<string, object> meta = (IReadOnlyDictionary<string, object>)response[ "metadata" ];
		info = new Metadata.FileInfo( meta );
	}

	static byte[]? extractBytes( IReadOnlyDictionary<string, object> dict, string key, int length )
	{
		if( !dict.TryGetValue( key, out object? obj ) )
			return null;

		byte[] result;
		if( obj is string str )
			result = Utils.bytesFromHex( str );
		else if( obj is byte[] bytes )
			result = bytes;
		else
			throw new ArgumentException( $"Unexpected type of the response field \"{key}\"" );

		if( result.Length == length )
			return result;
		throw new ArgumentException( $"Unexpected length of the response field \"{key}\"; expected {length} bytes, got {result.Length}" );
	}
}