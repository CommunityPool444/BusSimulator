using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using BusSimulator.Api;

namespace BusSimulator
{
    public partial class ControlWindow : Window
    {
        private readonly HttpClient client;

        public ControlWindow(Uri baseAddress, bool initialRunning)
        {
            InitializeComponent();
            client = new HttpClient(new HttpClientHandler { UseProxy = false });
            client.BaseAddress = baseAddress;
            ApiText.Text = "REST API: " + baseAddress;
            SetRunning(initialRunning);
        }

        private async void Start_Click(object sender, RoutedEventArgs e)
        {
            await SendCommand("api/simulation/start");
        }

        private async void Pause_Click(object sender, RoutedEventArgs e)
        {
            await SendCommand("api/simulation/pause");
        }

        private async void Reset_Click(object sender, RoutedEventArgs e)
        {
            await SendCommand("api/simulation/reset");
        }

        // Отправляем POST и выводим полученный ответ.
        private async Task SendCommand(string path)
        {
            try
            {
                using (var response = await client.PostAsync(path, null))
                {
                    string json = await response.Content.ReadAsStringAsync();
                    var result = new JavaScriptSerializer().Deserialize<ApiResponse>(json);
                    ResponseText.Text = "POST /" + path + " — " + (int)response.StatusCode
                        + "\n" + result.Message;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                ResponseText.Text = "Нет связи с симулятором.";
            }
        }

        // MainWindow сообщает актуальное состояние модели.
        public void SetRunning(bool running)
        {
            StateText.Text = running ? "Состояние: запущено" : "Состояние: пауза";
            StartButton.IsEnabled = !running;
            PauseButton.IsEnabled = running;
        }

        protected override void OnClosed(EventArgs e)
        {
            client.Dispose();
            base.OnClosed(e);
        }
    }
}
