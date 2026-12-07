// Enables C# 9 `init` accessors on netstandard2.1 and in Unity (which lacks this type).
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}
