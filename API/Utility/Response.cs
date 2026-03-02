namespace API.Utility
{
    public class Response<T>
    {
        public bool IsSuccess { get; set; }
        public T? Data { get; set; }
        public string? Error { get; set; }
        public string? Message { get; set; }

        public Response(bool IsSuccess,T data,string? error,string? message)
        {
            IsSuccess= IsSuccess;
            Data= data;
            Error= error;
            Message= message;
        }

        public static Response<T> Success(T data, string? message = "") => new(true, data,null, message);
        public static Response<T> Failure(string error) => new(false, default, error, null);
    }
}
