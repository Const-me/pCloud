namespace PCloud;

/// <summary>Compatibility stuff to make it build for the legacy .NET 4.8 framework shipped with Windows</summary>
static class DesktopCompat
{
	public static bool TryDequeue<T>( this Queue<T> queue, out T? result )
	{
		if( queue.Count > 0 )
		{
			result = queue.Dequeue();
			return true;
		}
		result = default( T );
		return false;
	}

	public static bool enumDefined<T>( T e ) where T : Enum =>
		Enum.IsDefined( typeof( T ), e );
}