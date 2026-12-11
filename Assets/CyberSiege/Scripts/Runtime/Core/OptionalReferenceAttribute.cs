using System;

namespace CyberSiege
{
    /// <summary>Marks an object field that may legitimately stay empty (skipped by the editor link validator).</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class OptionalReferenceAttribute : Attribute
    {
    }
}
