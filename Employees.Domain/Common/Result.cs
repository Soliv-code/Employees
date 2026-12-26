using System.Text.Json.Serialization;
using static Employees.Domain.Common.Error;

namespace Employees.Domain.Common;

/// <summary>
/// Типизированная ошибка. Вместо магических строк и исключений для бизнес-ошибок.
/// </summary>
public record Error(string Code, string Message, ErrorType Type)
{
    public enum ErrorType
    {
        NotFound,
        Conflict,
        BadRequest,
        Validation,
        Internal
    }

    // Фабричные методы для удобства
    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);
    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
    public static Error BadRequest(string code, string message) => new(code, message, ErrorType.BadRequest);
    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);
    public static Error Internal(string code, string message) => new(code, message, ErrorType.Internal);
}

public class Result<T>
{
    public T? Value { get; }
    public Error? Error { get; }

    public bool IsSuccess => Error is null;
    public bool IsFailure => Error is not null;

    /// <summary>
    /// Единственный конструктор для JSON-десериализации.
    /// Принимает оба свойства, чтобы сериализатор мог восстановить объект из кэша.
    /// </summary>
    [JsonConstructor]
    private Result(T? value, Error? error)
    {
        Value = value;
        Error = error;
    }

    /// <summary>
    /// Создаёт успешный результат. Используется в бизнес-коде.
    /// </summary>
    public static Result<T> Success(T value) => new(value, null);

    /// <summary>
    /// Создаёт результат с ошибкой. Используется в бизнес-коде.
    /// </summary>
    public static Result<T> Failure(Error error) => new(default, error);
}

// Если нужен результат без возвращаемого значения (для команд типа Create/Update/Delete)
public class Result
{
    public Error? Error { get; }
    public bool IsSuccess => Error is null;
    public bool IsFailure => Error is not null;

    protected Result(Error? error) => Error = error;

    public static Result Success() => new(null);
    public static Result Failure(Error error) => new(error);
}