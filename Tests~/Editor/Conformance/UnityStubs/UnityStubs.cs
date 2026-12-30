#nullable disable
// Minimal UnityEngine / InputSystem surface for compiling the guide's C# examples in tests.
// Signatures match what the docs actually call (HtmlUiView : MonoBehaviour, GetComponent<T>,
// Mouse.current.position.ReadValue(), Screen.height, Application.Quit, Debug.Log, Texture,
// RenderTexture, Vector2). Nothing here is shipped: test assembly only.
namespace UnityEngine
{
    public class Object
    {
    }

    public class Component : Object
    {
        public T GetComponent<T>() where T : class => null;
    }

    public class Behaviour : Component
    {
    }

    public class MonoBehaviour : Behaviour
    {
    }

    public class Texture : Object
    {
    }

    public sealed class RenderTexture : Texture
    {
    }

    public struct Vector2
    {
        public float x;
        public float y;
    }

    public static class Screen
    {
        public static int height => 1080;
    }

    public static class Application
    {
        public static void Quit() { }
    }

    public static class Debug
    {
        public static void Log(object message) { }
    }

    public sealed class RequireComponent : System.Attribute
    {
        public RequireComponent(System.Type componentType) { }
    }
}

namespace UnityEngine.InputSystem
{
    public sealed class Mouse
    {
        public static Mouse current = new();
        public Vector2PositionControl position = new();

        public struct Vector2PositionControl
        {
            public UnityEngine.Vector2 ReadValue() => default;
        }
    }
}
