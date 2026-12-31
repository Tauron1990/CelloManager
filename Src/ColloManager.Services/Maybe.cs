using System.Reactive;

namespace ColloManager.Services;

/// <summary>An optional value for in-process contracts. It cannot be serialized; APIs transfer a nullable value instead.</summary>
public union Maybe<TValue>(TValue, Unit);