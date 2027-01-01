using System.Text.Json.Serialization;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Feedback;

public sealed record FeedbackUpdateRequest(EntityId Id, [property: JsonRequired] FeedbackState State, string? Answer);
