using Hearth.Kernel.Errors;

namespace Hearth.Kernel;

/// <summary>
/// The outcome of an operation that can fail with a typed error. Read <see cref="IsOk"/> first.
/// Kernel code returns these instead of throwing, so every expected failure carries a code and a location.
/// </summary>
/// <typeparam name="T">The type of the value on success.</typeparam>
public readonly struct Result<T>
{
    private readonly T? _value;
    private readonly HearthError? _error;

    private Result(T? value, HearthError? error)
    {
        _value = value;
        _error = error;
    }

    public bool IsOk => _error is null;

    public bool IsError => _error is not null;

    /// <summary>The success value. Throws <see cref="InvalidOperationException"/> on a failure, which is a caller bug.</summary>
    public T Value => _error is null
        ? _value!
        : throw new InvalidOperationException("Result holds an error: " + _error);

    public HearthError Error => _error ?? throw new InvalidOperationException("Result is ok.");

    public static Result<T> Ok(T value) => new(value, null);

    public static Result<T> Fail(HearthError error) => new(default, error);

    public Result<TOut> Map<TOut>(Func<T, TOut> project) =>
        _error is null ? Result<TOut>.Ok(project(_value!)) : Result<TOut>.Fail(_error);

    public Result<TOut> Bind<TOut>(Func<T, Result<TOut>> next) =>
        _error is null ? next(_value!) : Result<TOut>.Fail(_error);

    public T ValueOr(T fallback) => _error is null ? _value! : fallback;

    public override string ToString() => _error is null ? $"Ok({_value})" : $"Error({_error})";

    public static implicit operator Result<T>(T value) => Ok(value);

    public static implicit operator Result<T>(HearthError error) => Fail(error);
}

/// <summary>The outcome of an operation that succeeds with no value.</summary>
public readonly struct Result
{
    private Result(HearthError? error)
    {
        Error = error;
    }

    public bool IsOk => Error is null;

    public bool IsError => Error is not null;

    public HearthError? Error { get; }

    public static Result Ok() => new(null);

    public static Result Fail(HearthError error) => new(error);

    public Result<T> And<T>(Func<Result<T>> next) => Error is null ? next() : Result<T>.Fail(Error);

    public override string ToString() => Error is null ? "Ok" : $"Error({Error})";
}
