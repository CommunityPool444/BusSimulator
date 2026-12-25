using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Threading;

namespace BusSimulator.Api
{
    public sealed class LocalRestApi : IDisposable
    {
        private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        private readonly Dispatcher dispatcher;
        private readonly Func<string, ApiResponse> execute;
        private volatile bool closed;
        public Uri BaseAddress { get; private set; }

        public LocalRestApi(Dispatcher dispatcher, Func<string, ApiResponse> execute)
        {
            this.dispatcher = dispatcher;
            this.execute = execute;
            listener.Start(); // Windows выбирает свободный порт
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            BaseAddress = new Uri("http://127.0.0.1:" + port + "/");
            Task.Run((Action)Listen);
        }

        private void Listen()
        {
            while (!closed)
            {
                try
                {
                    using (TcpClient client = listener.AcceptTcpClient())
                    {
                        client.ReceiveTimeout = 3000;
                        HandleRequest(client.GetStream());
                    }
                }
                catch (Exception ex) when (closed || ex is IOException || ex is SocketException)
                {
                    // Закрытие окна или разрыв соединения прерывает ожидание.
                }
            }
        }

        private void HandleRequest(NetworkStream stream)
        {
            using (var reader = new StreamReader(stream, Encoding.ASCII))
            {
                // Например, POST /api/simulation/start HTTP/1.1
                string line = reader.ReadLine();
                if (line == null) return;
                string[] request = line.Split(' ');
                // Команды принимает локальное приложение. Запросы со страниц браузера пропускаем.
                while (!string.IsNullOrEmpty(line = reader.ReadLine()))
                    if (line.StartsWith("Origin:", StringComparison.OrdinalIgnoreCase)) return;

                ApiResponse result = request.Length == 3 && request[0] == "POST"
                    ? dispatcher.Invoke(() => execute(request[1]))
                    : new ApiResponse(405, false, "Используйте POST.");

                // Возвращаем ответ в окно управления.
                string json = new JavaScriptSerializer().Serialize(result);
                byte[] body = Encoding.UTF8.GetBytes(json);
                string header = "HTTP/1.1 " + result.StatusCode + " " + (HttpStatusCode)result.StatusCode + "\r\n"
                    + "Content-Type: application/json; charset=utf-8\r\n"
                    + "Content-Length: " + body.Length + "\r\nConnection: close\r\n\r\n";
                byte[] bytes = Encoding.ASCII.GetBytes(header);
                stream.Write(bytes, 0, bytes.Length);
                stream.Write(body, 0, body.Length);
            }
        }

        public void Dispose()
        {
            closed = true;
            listener.Stop();
        }
    }
}
