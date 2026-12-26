#if UNITY_EDITOR
using HtmlUi.Unity;
using NUnit.Framework;
using UnityEngine;

namespace HtmlUi.Tests.Unity;

/// <summary>Runtime texture registration: unregister drops the entry and is a no-op for unknown names.</summary>
[TestFixture]
public sealed class RuntimeTexturesTests
{
    private Texture2D texture;
    private RuntimeTextures textures;

    /// <summary>Set up.</summary>
    [SetUp]
    public void SetUp()
    {
        texture = new Texture2D(4, 3);
        textures = new RuntimeTextures();
        textures.Register("video", texture, false);
    }

    /// <summary>Tear down.</summary>
    [TearDown]
    public void TearDown()
    {
        if (texture != null) Object.DestroyImmediate(texture);
    }

    /// <summary>Registered texture resolves until unregistered.</summary>
    [Test]
    public void RegisteredTextureResolvesUntilUnregistered()
    {
        Assert.IsTrue(textures.Resolve("runtime:video").Texture != null);
        Assert.IsTrue(textures.TryGetSize("runtime:video", out float width, out float height));
        Assert.AreEqual(4f, width);
        Assert.AreEqual(3f, height);

        Assert.IsTrue(textures.Unregister("video"));
        Assert.AreEqual(ResolvedTexture.Missing, textures.Resolve("runtime:video"));
        Assert.IsFalse(textures.TryGetSize("runtime:video", out _, out _));
    }

    /// <summary>Unregistering twice or empty name is harmless.</summary>
    [Test]
    public void UnregisteringTwiceOrEmptyNameIsHarmless()
    {
        Assert.IsTrue(textures.Unregister("video"));
        Assert.IsFalse(textures.Unregister("video"));
        Assert.DoesNotThrow(() => textures.Unregister(null));
        Assert.DoesNotThrow(() => textures.Unregister(""));
        Assert.IsFalse(textures.Unregister(null));
        Assert.IsFalse(textures.Unregister(""));
    }
}
#endif
