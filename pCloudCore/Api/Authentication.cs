using System;
using System.Threading.Tasks;
using System.Reflection;

namespace PCloud
{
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

		static async Task<string> getDigest( this Connection conn )
		{
			var request = new RequestBuilder( "getdigest" );
			var response = await conn.send( request );
			return (string)response[ "digest" ];
		}

		/// <summary>Login with e-mail and password</summary>
		/// <remarks>Broken by pcloud around November 2026, no longer works</remarks>
		[Obsolete]
		public static async Task login( this Connection conn, string email, string password, bool usePlainLogin = false )
		{
			if( conn.isAuthenticated )
				await conn.logout();

			if( !conn.isEncrypted && usePlainLogin )
				throw new ArgumentException( "For security reasons, plaintext login should only be used over a TLS-encrypted connection" );

			RequestBuilder req = new RequestBuilder( "userinfo" );
			if( usePlainLogin )
			{
				req.add( "username", email );
				req.add( "password", password );
			}
			else
			{
				string digest = await conn.getDigest();
				string passwordDigest = Utils.sha1( password + Utils.sha1( email.ToLowerInvariant() ) + digest );
				req.add( "getauth", true );
				req.add( "username", email );
				req.add( "digest", digest );
				req.add( "passworddigest", passwordDigest );
			}

			// Set device global parameter
			req.add( "device", deviceInfoString );
			Response response = await conn.send( req );
			conn.onLogin( response );
		}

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

		/// <summary>Logout</summary>
		[Obsolete]
		public static async Task logout( this Connection conn )
		{
			RequestBuilder req = conn.newRequest( "logout" );
			Response response = await conn.send( req );
			conn.onLogout( response );
		}

		/// <summary>Change current user's password; requires SSL encrypted server connection.</summary>
		public static Task changePassword( this Connection conn, string oldPassword, string newPassword )
		{
			if( !conn.isEncrypted )
				throw new NotSupportedException( "For security reasons, you must use encrypted connection to change a password." );

			var req = conn.newRequest( "changepassword" );
			req.addSecret( "oldpassword", oldPassword );
			req.addSecret( "newpassword", newPassword );
			return conn.send( req );
		}
	}
}