// Records und init Setter brauchen diesen Typ. Neuere Laufzeiten bringen ihn mit, das Unity Profil nicht in jedem Fall.
#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}
#endif
