using ColloManager.Services.Logic.Feedback;

namespace CelloManager.Core.Logic.Feedback;

/// <summary>Tells what the current caller may do. Only the host knows the connection.</summary>
public interface IFeedbackAccessSource
{
    Task<FeedbackAccess> GetAccess();
}
