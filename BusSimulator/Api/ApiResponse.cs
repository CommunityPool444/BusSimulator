namespace BusSimulator.Api
{
    // Ответ REST API: HTTP-код, состояние моделирования и сообщение.
    public class ApiResponse
    {
        public int StatusCode { get; set; }
        public bool Running { get; set; }
        public string Message { get; set; }

        public ApiResponse() { } // конструктор для десериализации JSON

        public ApiResponse(int statusCode, bool running, string message)
        {
            StatusCode = statusCode;
            Running = running;
            Message = message;
        }
    }
}
