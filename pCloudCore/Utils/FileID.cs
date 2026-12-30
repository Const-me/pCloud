namespace PCloud;

readonly struct FileID
{
	readonly string? path;
	readonly long? id;

	public FileID( string path )
	{
		if( string.IsNullOrWhiteSpace( path ) || path[ 0 ] != '/' )
			throw new ArgumentException( "Expected absolute path to a remote file" );
		this.path = path;
	}

	public FileID( Metadata.FileInfo fi ) => id = fi.id;

	public void request( RequestBuilder req )
	{
		if( id.HasValue )
			req.add( "fileid", id.Value );
		else if( null != path )
			req.add( "path", path );
		else
			throw new InvalidOperationException();
	}
}