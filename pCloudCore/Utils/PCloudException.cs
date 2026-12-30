namespace PCloud;

/// <summary>The library throws these exceptions for well-formed responses with non-zero status codes</summary>
public sealed class PCloudException: ApplicationException
{
	/// <summary>Numeric error code received from an API endpoint</summary>
	/// <seealso href="https://docs.pcloud.com/errors/" />
	public int code { get; }

	internal PCloudException( int code, string message ) : base( message ) => this.code = code;
}