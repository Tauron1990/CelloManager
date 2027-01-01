using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IFeedbackManagerApi
{
    [Get("/access")]
    Task<FeedbackAccess> GetAccess();

    [Get("/expiring/{months}")]
    Task<int> CountExpiring(int months);

    [Post("/submit")]
    Task Submit([Body] FeedbackSubmission submission);

    [Put("/update")]
    Task Update([Body] FeedbackUpdateRequest request);

    [Put("/retention")]
    Task SaveRetention([Body] FeedbackRetention retention);

    [Delete("/delete/{id}")]
    Task Delete(EntityId id);
}
