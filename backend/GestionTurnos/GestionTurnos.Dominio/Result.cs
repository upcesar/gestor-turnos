namespace GestionTurnos.Dominio;

public enum ErrorType { Validation, Conflict, NotFound }

/// <summary>Una regla del negocio que no se cumple.</summary>
public sealed record Error(ErrorType Type, string Message, string? Title = null);

/// <summary>Resultado de una operación que puede incumplir una regla del negocio (ADR 000009).</summary>
public class Result
{
    protected Result(Error? error) => Error = error;

    public Error? Error { get; }
    public bool IsSuccess => Error is null;

    public static Result Success() => new((Error?)null);

    public static implicit operator Result(Error error) => new(error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value) : base(null) => _value = value;

    private Result(Error error) : base(error) { }

    /// <exception cref="InvalidOperationException">El resultado falló y no hay valor.</exception>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"El resultado falló: {Error!.Message}");

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(Error error) => new(error);
}
