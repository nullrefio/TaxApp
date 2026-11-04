using System.ComponentModel.DataAnnotations;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Models;

/// <summary>A W-2 PDF as uploaded. It is read once in memory and never stored or logged.</summary>
public class W2UploadModel : AbstractValidatableModel, IModel
{
    [Required]
    public byte[] Content { get; set; } = [];
}
