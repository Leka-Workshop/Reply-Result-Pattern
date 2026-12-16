namespace ExceptionHandling.Error
{
 /// <summary>
 /// Opt-in contract for custom error models that can represent any HTTP status code and carry extra data.
 /// Adds <c>Reply&lt;T, TError&gt;.HttpError(statusCode, message, payload)</c>. The status code is normalized
 /// by the library first (unsupported codes fall back to 500 "Internal Server Error").
 /// Independent of <see cref="IReplyHttpError{TSelf}"/> and <see cref="IReplyPayloadError{TSelf, TPayload}"/>.
 /// </summary>
 public interface IReplyHttpPayloadError<TSelf, TPayload> where TSelf : IReplyHttpPayloadError<TSelf, TPayload>
 {
  static abstract TSelf HttpError(int statusCode, string title, string message, TPayload payload);
 }
}
