using System.Diagnostics.CodeAnalysis;

namespace ExceptionHandling.Reply
{
 /// <summary>
 /// A reply that carries either a value of type <typeparamref name="T"/> or a custom error model
 /// <typeparamref name="TError"/>. Use it when an endpoint or a bounded context needs an error shape
 /// that the standard <see cref="Error.IError"/> does not offer.
 /// Reply&lt;T&gt; is the shortcut for Reply&lt;T, IError&gt; and converts to and from it implicitly.
 /// </summary>
 public sealed class Reply<T, TError> where TError : notnull
 {
  [MemberNotNullWhen(false, nameof(Error))]
  public bool IsSuccess { get; }

  [MemberNotNullWhen(true, nameof(Error))]
  public bool IsFailure => !IsSuccess;

  public T? Value { get; }

  public TError? Error { get; }

  private Reply(bool isSuccess, T? value, TError? error)
  {
   IsSuccess = isSuccess;
   Value = value;
   Error = error;
  }

  public static Reply<T, TError> Success(T value) => new(true, value, default);

  public static Reply<T, TError> Failure(TError error)
  {
   ArgumentNullException.ThrowIfNull(error);

   return new(false, default, error);
  }

  /// <summary>
  /// Pass the error of another reply with the same error model on, whatever its value type
  /// (the typed counterpart of <c>Reply&lt;T&gt;.Failure(reply)</c>).
  /// Throws if the other reply is a success.
  /// </summary>
  public static Reply<T, TError> Failure<TOther>(Reply<TOther, TError> reply)
  {
   ArgumentNullException.ThrowIfNull(reply);

   if (reply.IsSuccess)
   {
    throw new InvalidOperationException("Cannot create a failure from a successful reply!");
   }

   return new(false, default, reply.Error);
  }

  /// <summary>
  /// Pass the error of a reply with a different error model on, translating it with <paramref name="map"/>.
  /// Shorthand for <c>Failure(reply.MapError(map))</c>. Throws if the other reply is a success.
  /// </summary>
  public static Reply<T, TError> Failure<TOther, TOtherError>(Reply<TOther, TOtherError> reply, Func<TOtherError, TError> map)
   where TOtherError : notnull
  {
   ArgumentNullException.ThrowIfNull(reply);
   ArgumentNullException.ThrowIfNull(map);

   if (reply.IsSuccess)
   {
    throw new InvalidOperationException("Cannot create a failure from a successful reply!");
   }

   return Failure(map(reply.Error));
  }

  /// <summary>
  /// Return a value of type T as a Reply&lt;T, TError&gt; without calling Success(value).
  /// There is deliberately no implicit conversion from TError, because it would be ambiguous when T and TError are the same type.
  /// </summary>
  public static implicit operator Reply<T, TError>(T value) => Success(value);

  #region Composition

  /// <summary>
  /// Collapse the reply into a single result by handling both outcomes.
  /// </summary>
  public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<TError, TResult> onFailure)
  {
   ArgumentNullException.ThrowIfNull(onSuccess);
   ArgumentNullException.ThrowIfNull(onFailure);

   return IsSuccess ? onSuccess(Value!) : onFailure(Error);
  }

  /// <summary>
  /// Transform the value of a successful reply; a failure passes through unchanged.
  /// </summary>
  public Reply<TNext, TError> Map<TNext>(Func<T, TNext> map)
  {
   ArgumentNullException.ThrowIfNull(map);

   return IsSuccess
    ? Reply<TNext, TError>.Success(map(Value!))
    : Reply<TNext, TError>.Failure(Error);
  }

  /// <summary>
  /// Chain an operation that itself returns a reply; a failure short-circuits the chain.
  /// </summary>
  public Reply<TNext, TError> Bind<TNext>(Func<T, Reply<TNext, TError>> bind)
  {
   ArgumentNullException.ThrowIfNull(bind);

   return IsSuccess ? bind(Value!) : Reply<TNext, TError>.Failure(Error);
  }

  /// <summary>
  /// Translate the error into another error model, e.g. a domain error into an API error at a layer boundary.
  /// A successful reply keeps its value.
  /// </summary>
  public Reply<T, TNewError> MapError<TNewError>(Func<TError, TNewError> map) where TNewError : notnull
  {
   ArgumentNullException.ThrowIfNull(map);

   return IsSuccess
    ? Reply<T, TNewError>.Success(Value!)
    : Reply<T, TNewError>.Failure(map(Error));
  }

  #endregion
 }
}
