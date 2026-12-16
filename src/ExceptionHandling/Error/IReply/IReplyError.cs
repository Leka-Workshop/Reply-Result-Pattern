namespace ExceptionHandling.Error
{
 /// <summary>
 /// Opt-in contract for custom error models used with <c>Reply&lt;T, TError&gt;</c>.
 /// Implement it on your error type to get status helpers on the reply itself, e.g.
 /// <c>Reply&lt;Order, OrderError&gt;.NotFoundError("...")</c>. You decide what each kind of failure looks like
 /// for your model; the library only calls these factories.
 /// Error types that don't implement it (e.g. <c>string</c>) keep using <c>Reply&lt;T, TError&gt;.Failure(error)</c>.
 /// </summary>
 /// <typeparam name="TSelf">The implementing error type itself.</typeparam>
 public interface IReplyError<TSelf> where TSelf : IReplyError<TSelf>
 {
  static abstract TSelf ValidationError(string message);
  static abstract TSelf ForbiddenError(string message);
  static abstract TSelf NotFoundError(string message);
  static abstract TSelf ConflictError(string message);
  static abstract TSelf FatalError(string message);
 }
}
