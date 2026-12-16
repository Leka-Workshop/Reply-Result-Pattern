namespace ExceptionHandling.Error
{
 /// <summary>
 /// Opt-in contract for custom error models that accept extra data (a customer id, a field name, ...).
 /// Implementing it adds payload overloads to the <c>Reply&lt;T, TError&gt;</c> helpers, e.g.
 /// <c>Reply&lt;Customer, CustomerError&gt;.NotFoundError("not found", "C-001")</c>.
 /// The payload is typed (<typeparamref name="TPayload"/>), not <c>object?</c>.
 /// It is independent of <see cref="IReplyError{TSelf}"/>: implement either one, or both.
 /// </summary>
 /// <typeparam name="TSelf">The implementing error type itself.</typeparam>
 /// <typeparam name="TPayload">The type of the extra data.</typeparam>
 public interface IReplyPayloadError<TSelf, TPayload> where TSelf : IReplyPayloadError<TSelf, TPayload>
 {
  static abstract TSelf ValidationError(string message, TPayload payload);
  static abstract TSelf ForbiddenError(string message, TPayload payload);
  static abstract TSelf NotFoundError(string message, TPayload payload);
  static abstract TSelf ConflictError(string message, TPayload payload);
  static abstract TSelf FatalError(string message, TPayload payload);
 }
}
