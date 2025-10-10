namespace IVSoftware.Portable.Disposable.MSTest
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
        public CarefulAttribute(string? ofWhat = null)
        {
            OfWhat = ofWhat ?? string.Empty;
        }
        public string OfWhat { get; }
    }


    /// <summary>
    /// For simple [TestMethod] cases with a single outcome, this attribute
    /// advertises the expected result. The "idempotent" flag indicates whether
    /// the expected output can serve as a stable test limit. Timing-sensitive
    /// stopwatch tests, for example, would not be idempotent.
    /// </summary>
    internal class ExpectedAttribute : Attribute
    {
        public ExpectedAttribute(string expected)
        {
            Expected = expected;
        }

        public ExpectedAttribute(string expected, bool idempotent) : this(expected)
        {
            Idempotent = idempotent;
        }

        public string Expected { get; }
        public bool Idempotent { get; }
    }

}
