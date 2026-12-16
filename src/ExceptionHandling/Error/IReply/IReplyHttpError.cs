namespace ExceptionHandling.Error
{
 /// <summary>
 /// Opt-in contract for custom error models that can represent any HTTP status code.
 /// Implementing it adds <c>Reply&lt;T, TError&gt;.HttpError(statusCode, message, payload)</c>, the typed
 /// counterpart of <c>Reply.HttpError</c>. The library normalizes the status code first (unsupported codes
 /// fall back to 500 "Internal Server Error", like <c>Reply.HttpError</c>) and then calls <see cref="HttpError"/>
 /// with the normalized status code and its title.
 /// It is independent of <see cref="IReplyError{TSelf}"/>: implement either one, or both.
 /// </summary>
 /// <typeparam name="TSelf">The implementing error type itself.</typeparam>
 public interface IReplyHttpError<TSelf> where TSelf : IReplyHttpError<TSelf>
 {
  static abstract TSelf HttpError(int statusCode, string title, string message);
 }
}
