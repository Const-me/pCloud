using System;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace PCloud
{
	/// <summary>Connect to the server, optionally setting up SSL traffic encryption</summary>
	public static class Endpoint
	{
		/// <summary>API endpoint of the American data centre</summary>
		public const string host = "api.pcloud.com";
		/// <summary>API endpoint of the European data centre</summary>
		public const string hostEurope = "eapi.pcloud.com";

		const int port = 8398;
		const int portSsl = 8399;

		static int s_connectTimeout = 1024 * 4;

		/// <summary>Timeout for the <see cref="Connection.open" /> function, in milliseconds</summary>
		/// <remarks>The default value is slightly over 4 seconds</remarks>
		public static int connectTimeout
		{
			get => s_connectTimeout;
			set
			{
				if( value < 250 || value > 1000 * 60 * 2 )
					throw new ArgumentOutOfRangeException( nameof( value ),
						"Connection timeout preference is out of range; should be between 250 milliseconds and 2 minutes" );
				s_connectTimeout = value;
			}
		}

		static async Task<Stream> connectTcp( string hostDnsName, int tcpPortNumber, CancellationToken cancel )
		{
			TcpClient client = new TcpClient();
			try
			{
#if NETCOREAPP
				await client.ConnectAsync( hostDnsName, tcpPortNumber, cancel );
#else
				await client.ConnectAsync( hostDnsName, tcpPortNumber );
#endif
				return client.GetStream();
			}
			catch
			{
				client.Dispose();
				throw;
			}
		}

		static async Task<Stream> connectSsl( string hostDnsName, CancellationToken cancel )
		{
			Stream tcp = await connectTcp( hostDnsName, portSsl, cancel );
			SslStream sslStream;
			try
			{
				sslStream = new SslStream( tcp, false );
			}
			catch
			{
				tcp.Dispose();
				throw;
			}

			try
			{
				cancel.ThrowIfCancellationRequested();
#if NETCOREAPP
				SslClientAuthenticationOptions opts = new()
				{
					TargetHost = hostDnsName
				};
				await sslStream.AuthenticateAsClientAsync( opts, cancel );
#else
				await sslStream.AuthenticateAsClientAsync( hostDnsName );
#endif
				return sslStream;
			}
			catch
			{
				sslStream.Dispose();
				throw;
			}
		}

		/// <summary>Establish connection to the pCloud server.</summary>
		internal static async Task<Stream> connect( bool encryptTraffic, string hostDnsName = host )
		{
			try
			{
				using( CancellationTokenSource cts = new CancellationTokenSource() )
				{
					cts.CancelAfter( s_connectTimeout );
					CancellationToken cancel = cts.Token;
					Task<Stream> task = encryptTraffic ? connectSsl( hostDnsName, cancel ) : connectTcp( hostDnsName, port, cancel );
#if NETCOREAPP
					return await task.ConfigureAwait( false );
#else
					Task delay = Task.Delay( -1, cancel );
					await Task.WhenAny( task, delay ).ConfigureAwait( false );
					if( task.IsCompleted )
						return await task;
					disposeAsync( task );
					throw new TimeoutException( "Unable to connect to pCloud endpoint within the configured timeout" );
#endif
				}
			}
			catch( OperationCanceledException )
			{
				// TaskCanceledException derives from OperationCanceledException i.e. this catches both of these
				throw new TimeoutException( "Unable to connect to pCloud endpoint within the configured timeout" );
			}
		}

#if !NETCOREAPP
		static async void disposeAsync( Task<Stream> task )
		{
			try
			{
				using( Stream stm = await task.ConfigureAwait( false ) )
				{ }
			}
			catch { }
		}
#endif
	}
}