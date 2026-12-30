using System.Diagnostics;
namespace PCloud;

/// <summary><c>locationid</c> property from the <c>oauth2_token</c> response</summary>
public enum eServerLocation: byte
{
	/// <summary>Empty value</summary>
	Unknown = 0,
	/// <summary>United States DC, api.pcloud.com host DNS name</summary>
	America = 1,
	/// <summary>European DC, eapi.pcloud.com host DNS name</summary>
	Europe = 2,
}

/// <summary>Successful response from the <see cref="Authentication.authToken"/> extension method</summary>
public readonly struct BearerToken
{
	/// <summary>Server location to connect</summary>
	/// <seealso cref="endpoint" />
	public eServerLocation location { get; }

	/// <summary>Endpoint to connect</summary>
	public string endpoint => location switch
	{
		eServerLocation.America => Endpoint.host,
		eServerLocation.Europe => Endpoint.hostEurope,
		_ => throw new InvalidOperationException( "The structure appears to be uninitialized" ),
	};

	/// <summary>Bearer access token</summary>
	public string token { get; }

	internal BearerToken( Response response )
	{
		// Lower level classes in this DLL convert failed responses to exceptions before this constructor is called
		Debug.Assert( Convert.ToInt32( response.dict[ "result" ] ) == 0 );

		// That indexer throws on missing properties
		location = (eServerLocation)Convert.ToByte( response[ "locationid" ] );
		if( !locationGood( location ) )
			throw new ArgumentException( "Unexpected \"locationid\" value" );

		object obj = response[ "token_type" ];
		if( !"bearer".Equals( obj as string, StringComparison.OrdinalIgnoreCase ) )
			throw new ArgumentException( "Unexpected \"token_type\" value" );

		obj = response[ "access_token" ];
		token = obj as string ?? throw new ArgumentException( "Unexpected type of the access_token response field" );
		if( string.IsNullOrWhiteSpace( token ) )
			throw new ArgumentException( "The \"access_token\" property is empty" );
	}

	static bool locationGood( eServerLocation location )
	{
#if NETCOREAPP
		if( !Enum.IsDefined( location ) )
			return false;
#else
		if( !DesktopCompat.enumDefined( location ) )
			return false;
#endif
		return location != eServerLocation.Unknown;
	}
}