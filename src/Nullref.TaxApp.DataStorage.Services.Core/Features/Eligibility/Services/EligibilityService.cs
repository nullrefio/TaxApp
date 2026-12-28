using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Eligibility.Services;

public interface IEligibilityService
{
    /// <summary>Saves the gate answers and reports which, if any, stop the return and what forms they would need.</summary>
    [CommandMethod]
    Task<EligibilityResultModel> Update(Guid taxReturnId, EligibilityAnswersModel model);
}

[ScopedLifetime]
public class EligibilityService : ReturnServiceBase, IEligibilityService
{
    public EligibilityService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<EligibilityResultModel> Update(Guid taxReturnId, EligibilityAnswersModel model)
    {
        model.Validate();

        var entity = await _context.TaxReturn
            .OwnedBy(_userContextService.UserId)
            .Where(x => x.Id == taxReturnId)
            .FirstOrDefaultAsync()
            .ThrowIfNotFoundAsync(nameof(_context.TaxReturn));

        entity.EligibilityAnswers = model.ToEntity();
        var stops = entity.EligibilityAnswers.ToStops();
        entity.EligibilityAnswers.IsFitConfirmed = stops.Count == 0;
        MarkEdited(entity);
        await _context.SaveChangesAsync();

        return new EligibilityResultModel { IsEligible = stops.Count == 0, Stops = stops };
    }
}
