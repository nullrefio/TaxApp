namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// The answers to the pre-account questions, stored as jsonb on <see cref="BrowserSession"/>. Yes/no answers are keyed by the
/// website's question id. Nothing personal is kept here.
/// </summary>
[ModelIgnore]
public class BrowserSessionAnswers
{
    public readonly struct MaxLengthValues
    {
        /// <summary>The longest question id accepted as a key of <see cref="YesNo"/>.</summary>
        public const int YesNo = 60;

        /// <summary>The most questions that can be answered.</summary>
        public const int MaxYesNoKeys = 40;
    }

    public Dictionary<string, bool> YesNo { get; set; } = [];

    /// <summary>How many W-2s the visitor said they got (4 means 4 or more).</summary>
    public int? JobCount { get; set; }
}
