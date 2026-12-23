using System.Reactive;
using System.Text.Json.Serialization;

namespace ColloManager.Services;

[JsonUnion(TypeClassifier = typeof(JsonUnionTypeStructuralClassifier))]
public union Maybe<TValue>(TValue, Unit);