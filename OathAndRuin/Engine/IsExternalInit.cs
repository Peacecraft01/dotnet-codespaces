// Lets the engine use C# 9 'init' properties when compiled for netstandard2.1
// (which is what Unity uses). Newer .NET versions already include this type,
// so it is only defined when it is missing.
#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}
#endif
