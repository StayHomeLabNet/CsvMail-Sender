using System.Text;

internal static class TestFiles
{
    public static string Root { get; } = Path.Combine(Path.GetTempPath(), "CsvMailSenderTests", Guid.NewGuid().ToString("N"));

    public static string WriteUtf8(string fileName, string text)
    {
        return WriteText(fileName, text, new UTF8Encoding(false));
    }

    public static string WriteText(string fileName, string text, Encoding encoding)
    {
        Directory.CreateDirectory(Root);
        var path = Path.Combine(Root, fileName);
        File.WriteAllText(path, text, encoding);
        return path;
    }

    public static string CreateDirectory(string directoryName)
    {
        var path = Path.Combine(Root, directoryName);
        Directory.CreateDirectory(path);
        return path;
    }
}

internal static class Assert
{
    public static void True(bool condition, string message = "Expected true.")
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    public static void False(bool condition, string message = "Expected false.")
    {
        if (condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    public static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Expected '{expected}', actual '{actual}'.");
        }
    }

    public static void SequenceEqual<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual)
    {
        if (expected.Count != actual.Count)
        {
            throw new InvalidOperationException($"Expected {expected.Count} items, actual {actual.Count}.");
        }

        for (var index = 0; index < expected.Count; index++)
        {
            Equal(expected[index], actual[index]);
        }
    }

    public static void Contains<T>(T expected, IEnumerable<T> actual)
    {
        if (!actual.Contains(expected))
        {
            throw new InvalidOperationException($"Expected collection to contain '{expected}'.");
        }
    }

    public static void Contains(string expected, string actual)
    {
        if (!actual.Contains(expected, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Expected text to contain '{expected}'.");
        }
    }

    public static TException Throws<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException ex)
        {
            return ex;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Expected exception '{typeof(TException).Name}', actual '{ex.GetType().Name}'.");
        }

        throw new InvalidOperationException($"Expected exception '{typeof(TException).Name}'.");
    }

    public static void DoesNotContain(string unexpected, string actual, StringComparison comparison)
    {
        if (actual.Contains(unexpected, comparison))
        {
            throw new InvalidOperationException($"Expected text not to contain '{unexpected}'.");
        }
    }
}
