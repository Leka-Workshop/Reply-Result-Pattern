using ExceptionHandling.Error;

namespace ExceptionHandling.Reply
{
 /// <summary>
 /// Status helpers for <see cref="Reply{T, TError}"/>, available when TError implements <see cref="IReplyError{TSelf}"/>.
 /// </summary>
 public static class ReplyTErrorHelpers
 {
  extension<T, TError>(Reply<T, TError>) where TError : notnull, IReplyError<TError>
  {
   public static Reply<T, TError> ValidationError(string message) =>
    Reply<T, TError>.Failure(TError.ValidationError(message));

   public static Reply<T, TError> ForbiddenError(string message) =>
    Reply<T, TError>.Failure(TError.ForbiddenError(message));

   public static Reply<T, TError> NotFoundError(string message) =>
    Reply<T, TError>.Failure(TError.NotFoundError(message));

   public static Reply<T, TError> ConflictError(string message) =>
    Reply<T, TError>.Failure(TError.ConflictError(message));

   public static Reply<T, TError> FatalError(string message) =>
    Reply<T, TError>.Failure(TError.FatalError(message));

   // The Exception overload may expose internal details so use it with caution.
   public static Reply<T, TError> FatalError(Exception ex)
   {
    ArgumentNullException.ThrowIfNull(ex);

    return Reply<T, TError>.Failure(TError.FatalError(ex.Message));
   }
  }

  /// <summary>
  /// Create a failure for any HTTP status code. Unsupported codes fall back to 500 (Internal Server Error).
  /// Available when TError implements <see cref="IReplyHttpError{TSelf}"/>.
  /// </summary>
  extension<T, TError>(Reply<T, TError>) where TError : notnull, IReplyHttpError<TError>
  {
   public static Reply<T, TError> HttpError(int statusCode, string message)
   {
    var (status, title) = StatusCodeTitles.Get(statusCode);

    return Reply<T, TError>.Failure(TError.HttpError(status, title, message));
   }
  }

  /// <summary>
  /// Overloads that carry extra, typed data. Available when TError implements
  /// <see cref="IReplyPayloadError{TSelf, TPayload}"/>.
  /// </summary>
  extension<T, TError, TPayload>(Reply<T, TError>) where TError : notnull, IReplyPayloadError<TError, TPayload>
  {
   public static Reply<T, TError> ValidationError(string message, TPayload payload) =>
    Reply<T, TError>.Failure(TError.ValidationError(message, payload));

   public static Reply<T, TError> ForbiddenError(string message, TPayload payload) =>
    Reply<T, TError>.Failure(TError.ForbiddenError(message, payload));

   public static Reply<T, TError> NotFoundError(string message, TPayload payload) =>
    Reply<T, TError>.Failure(TError.NotFoundError(message, payload));

   public static Reply<T, TError> ConflictError(string message, TPayload payload) =>
    Reply<T, TError>.Failure(TError.ConflictError(message, payload));

   public static Reply<T, TError> FatalError(string message, TPayload payload) =>
    Reply<T, TError>.Failure(TError.FatalError(message, payload));

   // The Exception overload may expose internal details so use it with caution.
   public static Reply<T, TError> FatalError(Exception ex, TPayload payload)
   {
    ArgumentNullException.ThrowIfNull(ex);

    return Reply<T, TError>.Failure(TError.FatalError(ex.Message, payload));
   }
  }

  /// <summary>
  /// HttpError with extra data. Available when TError implements <see cref="IReplyHttpPayloadError{TSelf, TPayload}"/>.
  /// </summary>
  extension<T, TError, TPayload>(Reply<T, TError>) where TError : notnull, IReplyHttpPayloadError<TError, TPayload>
  {
   public static Reply<T, TError> HttpError(int statusCode, string message, TPayload payload)
   {
    var (status, title) = StatusCodeTitles.Get(statusCode);

    return Reply<T, TError>.Failure(TError.HttpError(status, title, message, payload));
   }
  }
 }
}
