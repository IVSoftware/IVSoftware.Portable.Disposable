using System;

namespace IVSoftware.Portable.Disposable
{
    internal class CanonicalAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Property)]
    internal class IndexerAttribute : Attribute
    {
    }

    internal class CarefulAttribute : Attribute
    {
        public CarefulAttribute(string ofWhat = null)
        {
            OfWhat = ofWhat ?? string.Empty;
        }
        public string OfWhat { get; }
    }
}
