using System;
using System.IO;
using NUnit.Framework;
using HtmlUi.Text;

namespace HtmlUi.Tests.Text.Fonts;

/// <summary>Covers weight, style, generic-family and fallback resolution in the font library.</summary>
[TestFixture]
internal class FontLibraryTests
{
    private static FontFace Load(string file) => FontFace.Load(File.ReadAllBytes(TestPaths.Font(file)), file);

    /// <summary>Library with.</summary>
    private static FontLibrary LibraryWith(out FontFace regular, out FontFace bold, out FontFace boldItalic)
    {
        regular = Load("RobotoCondensed-Regular.ttf");
        bold = Load("RobotoCondensed-Bold.ttf");
        boldItalic = Load("RobotoCondensed-BoldItalic.ttf");
        var library = new FontLibrary();
        library.Register("Test Sans", 400, false, regular);
        library.Register("Test Sans", 700, false, bold);
        library.Register("Test Sans", 700, true, boldItalic);
        return library;
    }

    /// <summary>Exact weight and style.</summary>
    [Test]
    public void ExactWeightAndStyle()
    {
        FontLibrary library = LibraryWith(out FontFace regular, out FontFace bold, out FontFace boldItalic);
        Assert.AreSame(regular, library.Match(["Test Sans"], 400, false).Primary);
        Assert.AreSame(bold, library.Match(["Test Sans"], 700, false).Primary);
        Assert.AreSame(boldItalic, library.Match(["Test Sans"], 700, true).Primary);
    }

    /// <summary>Weight matching rules.</summary>
    [Test]
    public void WeightMatchingRules()
    {
        FontLibrary library = LibraryWith(out FontFace regular, out FontFace bold, out FontFace _);
        // 500 prefers 400 over 700.
        Assert.AreSame(regular, library.Match(["Test Sans"], 500, false).Primary);
        // 600 (above 500) prefers the next heavier available face.
        Assert.AreSame(bold, library.Match(["Test Sans"], 600, false).Primary);
        // 300 (below 400) prefers the closest below, here 400.
        Assert.AreSame(regular, library.Match(["Test Sans"], 300, false).Primary);
        // 900 prefers the heaviest available.
        Assert.AreSame(bold, library.Match(["Test Sans"], 900, false).Primary);
    }

    /// <summary>Prefer requested italic otherwise other.</summary>
    [Test]
    public void PreferRequestedItalicOtherwiseOther()
    {
        FontLibrary library = LibraryWith(out FontFace regular, out FontFace _, out FontFace boldItalic);
        Assert.AreSame(boldItalic, library.Match(["Test Sans"], 700, true).Primary);
        // No italic 400 exists, so the italic face at 700 is still preferred over upright 400? Style wins first.
        Assert.AreSame(boldItalic, library.Match(["Test Sans"], 400, true).Primary);
        Assert.AreSame(regular, library.Match(["Test Sans"], 400, false).Primary);
    }

    /// <summary>Family case insensitive.</summary>
    [Test]
    public void FamilyCaseInsensitive()
    {
        FontLibrary library = LibraryWith(out FontFace regular, out FontFace _, out FontFace _);
        Assert.AreSame(regular, library.Match(["TEST SANS"], 400, false).Primary);
        Assert.AreSame(regular, library.Match(["test sans"], 400, false).Primary);
    }

    /// <summary>Generic names map to registered families.</summary>
    [Test]
    public void GenericNamesMapToRegisteredFamilies()
    {
        var library = new FontLibrary();
        FontFace regular = Load("RobotoCondensed-Regular.ttf");
        FontFace bold = Load("RobotoCondensed-Bold.ttf");
        library.Register("sans-serif", 400, false, regular);
        library.Register("serif", 700, false, bold);
        Assert.AreSame(regular, library.Match(["sans-serif"], 400, false).Primary);
        Assert.AreSame(bold, library.Match(["serif"], 700, false).Primary);
        // monospace/system-ui unregistered: falls through to last-resort faces, never throws.
        Assert.That(library.Match(["monospace"], 400, false).Primary, Is.Not.Null);
        Assert.That(library.Match(["system-ui"], 400, false).Primary, Is.Not.Null);
        Assert.AreSame(regular, library.Match(["sans-serif"], 400, false).Primary);
        _ = bold;
    }

    /// <summary>Stack order and fallback.</summary>
    [Test]
    public void StackOrderAndFallback()
    {
        FontLibrary library = LibraryWith(out FontFace regular, out FontFace bold, out FontFace _);
        FontChain stack = library.Match(["Missing Family", "Test Sans"], 400, false);
        Assert.AreSame(regular, stack.Primary);
        // Find falls back to a face containing the glyph, else primary.
        Assert.AreSame(regular, stack.Find('A').Face);
        Assert.AreSame(regular, stack.Find(0x25C4).Face);
        Assert.AreSame(regular, stack.Find(0x10FFFF).Face);
        Assert.That(stack.NormalLineHeight, Is.EqualTo(regular.Ascender - regular.Descender + regular.LineGap).Within(1e-6f));
        _ = bold;
    }

    /// <summary>Stack includes every listed family then last resort.</summary>
    [Test]
    public void StackIncludesEveryListedFamilyThenLastResort()
    {
        var library = new FontLibrary();
        FontFace regular = Load("RobotoCondensed-Regular.ttf");
        FontFace bold = Load("RobotoCondensed-Bold.ttf");
        library.Register("Alpha", 400, false, regular);
        library.Register("Beta", 400, false, bold);
        FontChain stack = library.Match(["Beta", "Alpha"], 400, false);
        Assert.AreSame(bold, stack.Primary);
        // Both faces are in the stack, so fallback still finds a containing face.
        Assert.AreSame(bold, stack.Find('A').Face);
    }

    /// <summary>Cache returns same stack.</summary>
    [Test]
    public void CacheReturnsSameStack()
    {
        FontLibrary library = LibraryWith(out FontFace _, out FontFace _, out FontFace _);
        FontChain first = library.Match(["Test Sans"], 400, false);
        FontChain second = library.Match(["Test Sans"], 400, false);
        Assert.AreSame(first, second);
    }

    /// <summary>Empty library has no stack.</summary>
    [Test]
    public void EmptyLibraryHasNoStack()
    {
        var library = new FontLibrary();
        Assert.IsNull(library.Match(["Anything"], 400, false));
    }

    /// <summary>Unlisted families still resolve via last resort.</summary>
    [Test]
    public void UnlistedFamiliesStillResolveViaLastResort()
    {
        FontLibrary library = LibraryWith(out FontFace regular, out FontFace _, out FontFace _);
        FontChain stack = library.Match(["Nope"], 400, false);
        Assert.AreSame(regular, stack.Primary);
    }
}
