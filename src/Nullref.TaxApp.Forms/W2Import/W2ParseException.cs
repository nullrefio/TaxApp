namespace Nullref.TaxApp.Forms.W2Import;

/// <summary>The upload is not a W-2 this parser can read. <see cref="Exception.Message"/> is safe to show to the person.</summary>
public sealed class W2ParseException(string message, Exception? inner = null) : Exception(message, inner);
