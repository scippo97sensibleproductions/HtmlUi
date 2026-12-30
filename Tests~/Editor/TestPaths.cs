using System.IO;
using System.Runtime.CompilerServices;

namespace HtmlUi.Tests;

/// <summary>Locates test data next to the sources, so the same tests run in Unity and from the command line.</summary>
internal static class TestPaths
{
    /// <summary>Full path of a font shipped for tests, e.g. "RobotoCondensed-Regular.ttf".</summary>
    public static string Font(string fileName) => Path.Combine(TestRoot(), "Fonts~", fileName);

    /// <summary>Test root.</summary>
    private static string TestRoot([CallerFilePath] string path = "") => Path.GetDirectoryName(path);
}
