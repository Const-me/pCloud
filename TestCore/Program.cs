using PCloud;
using PCloud.Metadata;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
namespace TestCore;

static partial class Program
{
	const string localFile = @"C:\Temp\pCloud.pdf";
	const string remoteFile = @"/Getting started with pCloud.pdf";

	// TODO: `code=` parameters of the "Request files" link
	const string uploadLinkCode = "";

	const bool ssl = true;

	static async Task testPublicUpload()
	{
		using var conn = await Connection.open( ssl, Endpoint.hostEurope );
		Console.WriteLine( "Connected OK" );

		byte[] payload = "Hello, world!"u8.ToArray();
		using var ms = new MemoryStream( payload, false );
		const string from = "Test";
		await conn.uploadToLink( "hello.txt", ms, uploadLinkCode, from );
		Console.WriteLine( "Uploaded" );
	}

	static async Task authenticate()
	{
		using var conn = await Connection.open( ssl, Endpoint.hostEurope );

		string appId = TestUtils.appId;
		string url = Authentication.authUrl( appId );
		if( OperatingSystem.IsWindows() )
		{
			ProcessStartInfo psi = new()
			{
				FileName = url,
				UseShellExecute = true
			};
			using var proc = Process.Start( psi );
		}
		else
		{
			Console.WriteLine( "Please open the following URL in the web browser:" );
			Console.WriteLine( url );
		}

		Console.WriteLine( "Paste the \"access code\" here:" );
		string? code = Console.ReadLine();
		BearerToken tok = await conn.authToken( appId, TestUtils.appSecret, code! );
		Console.WriteLine( "Authenticated OK. API endpoint {0}, auth token below:", tok.endpoint );
		Console.WriteLine( tok.token );

		await conn.checkAuth();
		Console.WriteLine( "Verified the access" );
	}

	static async Task<Connection> connectAndAuth()
	{
		var conn = await Connection.open( ssl, Endpoint.hostEurope, TestUtils.authToken );
		try
		{
			await conn.checkAuth();
			Console.WriteLine( "Authenticate OK" );
			return conn;
		}
		catch
		{
			conn.Dispose();
			throw;
		}
	}

	static async Task testListFolder()
	{
		using var conn = await connectAndAuth();

		var fi = await conn.listFolder();
		Console.WriteLine( "List folder: {0}", fi );

		// Test multiplexed access: list subfolders in parallel
		var subfolders = fi!.children!.OfType<FolderInfo>().ToArray();

		// Start list operations from the current thread
		// var tasks = subfolders.Select( f => conn.getFiles( f ) ).ToArray();

		// Start list operations from different threads / each, of the thread pool.
		var tasks = subfolders.Select( f => Task.Run( () => conn.getFiles( f ) ) ).ToArray();

		await Task.WhenAll( tasks );

		// I know they're parallel because I've disabled SSL and looked at the traffic in Wireshark.
		Console.WriteLine( "Completed {0} parallel tasks", tasks.Length );
	}

	static async Task testDownloads()
	{
		using Connection conn = await connectAndAuth();
		FileLink link = await conn.getFileLink( remoteFile );
		using HttpClient client = new();
		using Stream response = await client.GetStreamAsync( link.makeUrl() );
		using FileStream dest = File.Create( localFile );
		await response.CopyToAsync( dest );
		Console.WriteLine( "Downloaded a file; saved there: " + localFile );
	}

	static async Task testFoldersAndFiles()
	{
		using var conn = await connectAndAuth();

		FolderInfo dir = await conn.createFolder( "NetCoreTest" );
		Console.WriteLine( "Created folder: {0}", dir );

		dir = await conn.renameFolder( dir, "OtherName" );
		Console.WriteLine( "Renamed folder: {0}", dir );

		var fd = await conn.createFile( dir, "test.txt", FileMode.Create, FileAccess.Write );
		Console.WriteLine( "Opened a file: {0}", fd );

		string sourceString = "Hello, world";
		MemoryStream ms = new MemoryStream( Encoding.UTF8.GetBytes( sourceString ), false );
		await conn.writeFile( fd, ms, ms.Length );
		Console.WriteLine( "Wrote the file" );
		await conn.closeFile( fd );
		Console.WriteLine( "Closed the file" );

		fd = await conn.createFile( fd.fileId, FileMode.Open, FileAccess.Read );
		Console.WriteLine( "Opened the file for reading: {0}", fd );
		var fileSize = await conn.getFileSize( fd );
		Console.WriteLine( "Got the file size: {0}", fileSize );
		MemoryStream msRead = new MemoryStream();
		await conn.readFile( fd, msRead, fileSize.length );
		Console.WriteLine( "Read file: \"{0}\"", Encoding.UTF8.GetString( msRead.ToArray() ) );

		var checksum = await conn.checksumFileSlice( fd, 0, fileSize.length );
		Console.WriteLine( "checksumFileSlice: {0}", checksum );

		await conn.closeFile( fd );
		Console.WriteLine( "Closed the file" );

		dir = ( await conn.listFolder( dir.id ) )!;
		Console.WriteLine( "Refreshed the folder: {0}", dir );

		await conn.deleteFile( fd.fileId );
		Console.WriteLine( "Deleted the file" );

		dir = ( await conn.listFolder( dir.id ) )!;
		Console.WriteLine( "Refreshed the folder: {0}", dir );

		await conn.deleteFolder( dir );
		Console.WriteLine( "Deleted the folder" );
	}

	static async Task testChecksums()
	{
		using var conn = await connectAndAuth();
		Checksums result = await conn.fileChecksums( remoteFile );

		using FileStream file = File.OpenRead( localFile );
		byte[] hash = SHA1.HashData( file );
		if( !hash.SequenceEqual( result.sha1 ) )
			throw new ApplicationException( "SHA1 mismatch" );

		if( result.sha256 != null )
		{
			file.Seek( 0, SeekOrigin.Begin );
			hash = SHA256.HashData( file );
			if( !hash.SequenceEqual( result.sha256 ) )
				throw new ApplicationException( "SHA256 mismatch" );
		}

		if( result.md5 != null )
		{
			file.Seek( 0, SeekOrigin.Begin );
			hash = MD5.HashData( file );
			if( !hash.SequenceEqual( result.sha256 ) )
				throw new ApplicationException( "MD5 mismatch" );
		}

		Console.WriteLine( "Hash sums good" );
	}

	static async Task Main( string[] args )
	{
		try
		{
			// await authenticate(); return;
			// await testPublicUpload();
			// await testDownloads();
			await testListFolder();
			// await testFoldersAndFiles();
			// await testChecksums();
		}
		catch( Exception ex )
		{
			Console.WriteLine( "Failed: {0}\n{1}", ex.Message, ex.ToString() );
		}
	}
}