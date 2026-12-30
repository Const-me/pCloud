namespace TestCore;

static class TestUtils
{
	static string getEnv( string name )
	{
		string? str = Environment.GetEnvironmentVariable( name );
		if( !string.IsNullOrWhiteSpace( str ) )
			return str.Trim();
		throw new ApplicationException( "Environment variable is missing: " + name );
	}

	public static string appId => getEnv( "APP_ID" );
	public static string appSecret => getEnv( "APP_SECRET" );
	public static string authToken => getEnv( "AUTH_TOKEN" );
}