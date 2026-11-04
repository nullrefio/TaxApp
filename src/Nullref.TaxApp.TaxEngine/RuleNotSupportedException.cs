namespace Nullref.TaxApp.TaxEngine;

/// <summary>
/// The return needs a form or rule the engine does not implement. Carries the gate reason so the
/// service can turn it into a 422 that names the forms the filer needs, instead of printing a wrong
/// return.
/// </summary>
public sealed class RuleNotSupportedException : Exception
{
    public RuleNotSupportedException(GateReasonConstants reason, string message) : base(message)
    {
        Reason = reason;
    }

    public GateReasonConstants Reason { get; }
}

/// <summary>The input is malformed or incomplete in a way the engine cannot compute around (a missing box 14b code, a wrong number of filers).</summary>
public sealed class ReturnInputException : Exception
{
    public ReturnInputException(string message) : base(message)
    {
    }
}
