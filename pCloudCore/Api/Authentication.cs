using System.Reflection;
namespace PCloud;

/// <summary>RPCs related to authentication</summary>
public static class Authentication
{
	static Authentication()
	{
		Assembly ass = Assembly.GetEntryAssembly()!;
		var apa = ass.GetCustomAttribute<AssemblyProductAttribute>();
		if( null != apa )
			deviceInfoString = $"{apa.Product}, {ass.GetName().Version}";
		else
			deviceInfoString = ass.FullName!;
	}

	/// <summary>Apparently, their web interface shows that data for live sessions. Good idea to set into something more descriptive before using the library.</summary>
	public static string deviceInfoString;

	/// <summary>Construct URL for a web browser to authenticate with OAuth 2</summary>
	/// <remarks>On success, that web page contains single-use access code.<br/>
	/// Also hostname to connect i.e. tells whether the storage is in Europe or US</remarks>
	public static string authUrl( string appId )
	{
		if( string.IsNullOrWhiteSpace( appId ) )
			throw new ArgumentException( "Empty application ID", nameof( appId ) );
		appId = Uri.EscapeDataString( appId.Trim() );
		return $"https://my.pcloud.com/oauth2/authorize?client_id={appId}&response_type=code";
	}

	/// <summary>Obtain a bearer token, after user authorized the app using the URL constructed by <see cref="authUrl" /> function.</summary>
	/// <param name="conn">Server connection</param>
	/// <param name="appId">"Client ID" of the application, from https://docs.pcloud.com/my_apps/</param>
	/// <param name="appSecret">"Client secret" of the application, from the same web page</param>
	/// <param name="code">Access code from the auth web page</param>
	/// <returns></returns>
	public static async Task<BearerToken> authToken( this Connection conn, string appId, string appSecret, string code )
	{
		RequestBuilder req = new RequestBuilder( "oauth2_token" );
		req.add( "client_id", appId );
		req.add( "client_secret", appSecret );
		req.add( "code", code );
		Response response = await conn.send( req );
		BearerToken result = new BearerToken( response );
		conn.setAuthToken( result.token );
		return result;
	}

	/// <summary>Throw an exception if the access token is missing or invalid</summary>
	public static Task checkAuth( this Connection conn )
	{
		if( string.IsNullOrWhiteSpace( conn.authToken ) )
			throw new InvalidOperationException( "The connection is missing the access token" );
		RequestBuilder req = conn.newRequest( "userinfo" );
		return conn.send( req );
	}
}