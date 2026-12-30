namespace PCloud
{
	/// <summary>File operations RPCs</summary>
	public static class FileOperations
	{
		/// <summary>"metadata" property of the response</summary>
		internal static IReadOnlyDictionary<string, object> metadata( this Response response )
		{
			return (IReadOnlyDictionary<string, object>)response.dict[ "metadata" ];
		}

		/// <summary>Upload a file.</summary>
		public static async Task<Metadata.FileInfo> uploadFile( this Connection conn, Metadata.FolderInfo folder, string name, Stream sourceStream, bool noPartial = true, bool renameIfExists = false )
		{
			sourceStream.rewind();
			var req = conn.newRequest( "uploadfile", sourceStream.Length );
			req.add( "folderid", folder.id );
			req.add( "filename", name );
			if( noPartial )
				req.add( "nopartial", true );
			if( renameIfExists )
				req.add( "renameifexists", true );
			req.unixTimestamps();

			var response = await conn.upload( req, sourceStream );
			return new Metadata.FileInfo( response.metadata() );
		}

		/// <summary>Delete a file</summary>
		public static Task deleteFile( this Connection conn, Metadata.FileInfo fi )
		{
			var req = conn.newRequest( "deletefile" );
			req.add( "fileid", fi.id );
			req.unixTimestamps();

			return conn.send( req );
		}

		/// <summary>Delete a file</summary>
		public static Task deleteFile( this Connection conn, long fileId )
		{
			var req = conn.newRequest( "deletefile" );
			req.add( "fileid", fileId );
			req.unixTimestamps();

			return conn.send( req );
		}

		/// <summary>Refresh file metadata</summary>
		public static async Task<Metadata.FileInfo> getFileInfo( this Connection conn, long id )
		{
			var req = conn.newRequest( "stat" );
			req.add( "fileid", id );
			req.unixTimestamps();

			var response = await conn.send( req );
			return new Metadata.FileInfo( response.metadata() );
		}

		/// <summary>Move file into another remote folder</summary>
		public static async Task<Metadata.FileInfo> moveFile( this Connection conn, Metadata.FileInfo file, long where )
		{
			RequestBuilder req = conn.newRequest( "renamefile" );
			req.add( "fileid", file.id );
			req.add( "tofolderid", where );
			req.unixTimestamps();
			var response = await conn.send( req );
			return new Metadata.FileInfo( response.metadata() );
		}

		static async Task<FileLink> getLink( Connection conn, FileID id )
		{
			// https://docs.pcloud.com/methods/streaming/getfilelink.html
			RequestBuilder req = conn.newRequest( "getfilelink" );
			id.request( req );
			req.unixTimestamps();
			req.add( "forcedownload", 1 );
			req.add( "skipfilename", 1 );

			Response response = await conn.send( req );
			return new FileLink( response );
		}

		/// <summary>Create temporary HTTP link to download the file</summary>
		public static Task<FileLink> getFileLink( this Connection conn, Metadata.FileInfo fi ) =>
			getLink( conn, new FileID( fi ) );

		/// <summary>Create temporary HTTP link to download the file identified by absolute remote path</summary>
		public static Task<FileLink> getFileLink( this Connection conn, string path ) =>
			getLink( conn, new FileID( path ) );

		static async Task<Checksums> checksumFile( Connection conn, FileID id )
		{
			// https://docs.pcloud.com/methods/file/checksumfile.html
			RequestBuilder req = conn.newRequest( "checksumfile" );
			id.request( req );
			req.unixTimestamps();

			Response response = await conn.send( req );
			return new Checksums( response );
		}

		/// <summary>Compute checksums of the file</summary>
		public static Task<Checksums> fileChecksums( this Connection conn, Metadata.FileInfo fi ) =>
			checksumFile( conn, new FileID( fi ) );

		/// <summary>Compute checksums of the file identified by absolute remote path</summary>
		public static Task<Checksums> fileChecksums( this Connection conn, string path ) =>
			checksumFile( conn, new FileID( path ) );
	}
}