namespace ServiceLib.Helper;

/// <summary>
/// Scope: desktop profile/subscription local fetches. SQLite-net's row iterator can stop
/// on a status other than DONE (e.g. BUSY) and return the prefix without throwing.
/// These reads request a final parameterized marker and only publish a complete list.
/// </summary>
internal static class VerifiedLocalRows
{
    internal static string NewMarker() => "local-read-complete:" + Guid.NewGuid().ToString("N");

    internal static List<T> RequireComplete<T>(List<T> rows, string marker, Func<T, string?> identity)
    {
        if (rows.Count == 0 || !string.Equals(identity(rows[^1]), marker, StringComparison.Ordinal))
            throw new IOException("The local data read ended before all rows were available.");
        rows.RemoveAt(rows.Count - 1);
        return rows;
    }
}
