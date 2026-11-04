using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Form.Models;

/// <summary>The printable packet. Built on request from the latest calculation and never stored.</summary>
[ReadOnly(true)]
public class FormFileModel : AbstractValidatableModel, IModel
{
    [Required]
    public byte[] Content { get; internal set; } = [];

    [Required]
    public string FileName { get; internal set; } = string.Empty;

    [Required]
    public string ContentType { get; internal set; } = "application/pdf";
}
