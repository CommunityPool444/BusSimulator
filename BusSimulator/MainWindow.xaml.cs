using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using BusSimulator.Models;
using BusSimulator.Api;
using BusSimulator.Simulation;

namespace BusSimulator
{
    public partial class MainWindow : Window
    {
        private BusSimulation simulation;
        private LocalRestApi api;
        private ControlWindow controlWindow;
        private bool closing;
        private bool isRunning;
        private TimeSpan? lastRenderingTime;
        private double lastFrameSeconds;
        private readonly Stopwatch frameClock = new Stopwatch();
        private double minuteFraction;
        private readonly HashSet<Bus> pendingDelays = new HashSet<Bus>();
        private readonly Dictionary<Bus, Border> busVisuals = new Dictionary<Bus, Border>();
        private readonly List<TextBlock> forwardLabels = new List<TextBlock>();
        private readonly List<TextBlock> backwardLabels = new List<TextBlock>();
        private readonly List<TextBlock> totalLabels = new List<TextBlock>();

        public MainWindow()
        {
            InitializeComponent();
            ResetSimulation();
            Loaded += (sender, args) => ShowControlWindow();
        }

        private void ResetSimulation()
        {
            StopRendering();
            minuteFraction = 0;
            pendingDelays.Clear();
            simulation = new BusSimulation();
            BusBox.Items.Clear();
            LogList.ItemsSource = simulation.Log.Entries;
            BuildRoute();
            Refresh();
        }

        private bool ApplySettings()
        {
            int passengers;
            if (!int.TryParse(PassengersBox.Text, out passengers) || passengers < 0 || passengers > 10)
            {
                return false;
            }
            simulation.MaxNewPassengers = passengers;
            return true;
        }

        // Обработчик REST-команд. Выполняется в UI-потоке через Dispatcher.
        private ApiResponse ExecuteCommand(string path)
        {
            if (closing) return new ApiResponse(503, false, "Приложение закрывается.");

            switch (path)
            {
                case "/api/simulation/start":
                    if (!isRunning)
                    {
                        if (!ApplySettings())
                            return new ApiResponse(400, false, "Количество новых пассажиров: целое число от 0 до 10.");
                        StartSimulation();
                    }
                    break;
                case "/api/simulation/pause":
                    PauseSimulation();
                    break;
                case "/api/simulation/reset":
                    ResetSimulation();
                    return new ApiResponse(200, false, "Моделирование сброшено.");
                default:
                    return new ApiResponse(404, isRunning, "Команда не найдена.");
            }
            return new ApiResponse(200, isRunning, isRunning ? "Моделирование запущено." : "Моделирование на паузе.");
        }

        private void StartSimulation()
        {
            isRunning = true;
            lastFrameSeconds = 0;
            lastRenderingTime = null;
            frameClock.Restart();
            CompositionTarget.Rendering += RenderFrame;
            Refresh();
        }

        private void PauseSimulation()
        {
            if (isRunning) AdvanceFrame();
            StopRendering();
            Refresh();
        }

        private void OpenControl_Click(object sender, RoutedEventArgs e)
        {
            ShowControlWindow();
        }

        private void ShowControlWindow()
        {
            if (closing) return;
            if (controlWindow != null)
            {
                if (controlWindow.WindowState == WindowState.Minimized)
                    controlWindow.WindowState = WindowState.Normal;
                controlWindow.Activate();
                return;
            }

            try
            {
                if (api == null)
                    api = new LocalRestApi(Dispatcher, ExecuteCommand);
                controlWindow = new ControlWindow(api.BaseAddress, isRunning) { Owner = this };
                controlWindow.Closed += (sender, args) => controlWindow = null;
                controlWindow.Left = Math.Max(SystemParameters.WorkArea.Left,
                    Math.Min(Left + ActualWidth + 8, SystemParameters.WorkArea.Right - controlWindow.Width));
                controlWindow.Top = Math.Max(SystemParameters.WorkArea.Top,
                    Math.Min(Top + 40, SystemParameters.WorkArea.Bottom - controlWindow.Height));
                controlWindow.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось открыть REST API: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddBus_Click(object sender, RoutedEventArgs e)
        {
            Bus bus = simulation.AddBus();
            if (bus == null) return;
            Refresh();
            BusBox.SelectedItem = bus;
        }

        private void Delay_Click(object sender, RoutedEventArgs e)
        {
            Bus bus = BusBox.SelectedItem as Bus;
            if (bus != null && bus.DelayMinutes == 0)
            {
                // В середине минуты автобус уже частично проехал перегон.
                // Применяем задержку на ближайшей границе минуты, без скачка назад.
                if (minuteFraction > 0) pendingDelays.Add(bus);
                else bus.AddDelay(3, simulation.Minute);
            }
            Refresh();
        }

        private void BusBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (simulation != null)
            {
                RefreshBusStatus();
                UpdateBusSelection();
            }
        }

        private void StopRendering()
        {
            CompositionTarget.Rendering -= RenderFrame;
            isRunning = false;
            frameClock.Reset();
            lastFrameSeconds = 0;
            lastRenderingTime = null;
        }

        private void RenderFrame(object sender, EventArgs e)
        {
            if (!isRunning) return;
            // WPF может вызвать Rendering несколько раз для одного кадра.
            RenderingEventArgs frame = e as RenderingEventArgs;
            if (frame != null)
            {
                if (lastRenderingTime == frame.RenderingTime) return;
                lastRenderingTime = frame.RenderingTime;
            }
            AdvanceFrame();
        }

        private void AdvanceFrame()
        {
            // Время берётся из монотонных часов, а не из числа кадров.
            // Один перегон по-прежнему занимает 4 реальные секунды.
            double now = frameClock.Elapsed.TotalSeconds;
            double elapsed = Math.Max(0, now - lastFrameSeconds);
            lastFrameSeconds = now;
            minuteFraction += elapsed;
            bool changed = false;
            while (minuteFraction >= 1.0)
            {
                minuteFraction -= 1.0;
                simulation.Tick();
                foreach (Bus bus in pendingDelays)
                    bus.AddDelay(3, simulation.Minute);
                pendingDelays.Clear();
                changed = true;
            }
            if (changed) Refresh();
            AnimateBuses(elapsed);
        }

        private void Refresh()
        {
            foreach (Bus bus in simulation.Buses)
                if (!BusBox.Items.Contains(bus)) BusBox.Items.Add(bus);
            if (BusBox.SelectedIndex < 0 && BusBox.Items.Count > 0) BusBox.SelectedIndex = 0;

            if (controlWindow != null) controlWindow.SetRunning(isRunning);
            PassengersBox.IsEnabled = !isRunning;
            AddButton.IsEnabled = simulation.Buses.Count < BusSimulation.MaxBuses;
            int time = 8 * 60 + simulation.Minute;
            ClockText.Text = string.Format("День {0}, {1:00}:{2:00}{3}", time / 1440 + 1,
                time / 60 % 24, time % 60, isRunning ? "" : " (пауза)");
            StatisticsText.Text = string.Format(
                "Автобусов: {0}   |   Ожидают: {1}   |   Сели: {2}   |   Доставлено: {3}   |   Среднее ожидание: {4:F1} мин.   |   Задержек: {5}",
                simulation.Buses.Count, simulation.WaitingCount, simulation.Statistics.Boarded,
                simulation.Statistics.Delivered, simulation.Statistics.AverageWait, simulation.Statistics.Delays);
            RefreshBusStatus();
            UpdateRoute();
        }

        private void RefreshBusStatus()
        {
            Bus bus = BusBox.SelectedItem as Bus;
            DelayButton.IsEnabled = bus != null && bus.DelayMinutes == 0 && !pendingDelays.Contains(bus);
            if (bus == null)
            {
                BusStatusText.Text = "Выберите автобус, чтобы посмотреть его состояние.";
                return;
            }
            string location = simulation.Stops[bus.StopIndex].Name;
            if (bus.IsMoving)
                location += " → " + simulation.Stops[bus.StopIndex + bus.Direction].Name;
            string state = bus.DelayMinutes > 0 ? "задержка: " + bus.DelayMinutes + " мин." :
                (pendingDelays.Contains(bus) ? "задержка со следующей минуты" :
                (bus.IsMoving ? "в пути" : "на остановке"));
            BusStatusText.Text = string.Format("Автобус №{0}: {1}; {2}; пассажиров {3}/{4}.",
                bus.Id, location, state, bus.PassengerCount, Bus.Capacity);
        }

        private double StopX(double position)
        {
            return 65 + position * 154;
        }

        // Дорога и подписи создаются один раз при сбросе.
        private void BuildRoute()
        {
            RouteCanvas.Children.Clear();
            busVisuals.Clear();
            forwardLabels.Clear();
            backwardLabels.Clear();
            totalLabels.Clear();
            DrawRectangle(30, 78, 840, 68, Brushes.LightGray);
            Line line = new Line
            {
                X1 = 30,
                X2 = 870,
                Y1 = 112,
                Y2 = 112,
                Stroke = Brushes.White,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 5, 4 }
            };
            RouteCanvas.Children.Add(line);
            for (int i = 0; i < simulation.Stops.Count; i++)
            {
                double x = StopX(i);
                DrawRectangle(x - 5, 70, 10, 8, Brushes.Black);
                DrawRectangle(x - 5, 146, 10, 8, Brushes.Black);
                AddText(simulation.Stops[i].Name, x - 65, 8, 130, 15, Brushes.Black);
                forwardLabels.Add(AddText("", x - 65, 30, 130, 12, Brushes.Black));
                backwardLabels.Add(AddText("", x - 65, 48, 130, 12, Brushes.Black));
                totalLabels.Add(AddText("", x - 65, 164, 130, 13, Brushes.Black));
            }
            AddText("Прямой маршрут: от вокзала до депо и обратно", 200, 198, 500, 13, Brushes.DimGray);
        }

        // Подписи, цвет и количество автобусов обновляются только при событиях модели.
        private void UpdateRoute()
        {
            for (int i = 0; i < simulation.Stops.Count; i++)
            {
                BusStop stop = simulation.Stops[i];
                int forward = 0, backward = 0;
                foreach (Passenger passenger in stop.Waiting)
                {
                    if (passenger.Destination > i) forward++;
                    else backward++;
                }
                forwardLabels[i].Text = "К депо: " + forward + " чел.";
                backwardLabels[i].Text = "К вокзалу: " + backward + " чел.";
                totalLabels[i].Text = "Всего ждут: " + stop.Waiting.Count;
            }
            foreach (Bus bus in simulation.Buses)
            {
                Border body;
                if (!busVisuals.TryGetValue(bus, out body))
                {
                    body = new Border
                    {
                        Width = 34,
                        Height = 24,
                        BorderBrush = Brushes.Black,
                        Child = new TextBlock
                        {
                            Text = "№" + bus.Id,
                            Foreground = Brushes.White,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center,
                            FontSize = 12
                        }
                    };
                    // Базовое положение неизменно: двигаем только RenderTransform.
                    // Это не запускает Measure/Arrange у Canvas на каждом кадре.
                    Canvas.SetLeft(body, 0);
                    Canvas.SetTop(body, 0);
                    body.UseLayoutRounding = false;
                    body.SnapsToDevicePixels = false;
                    body.RenderTransform = new TranslateTransform(
                        StopX(bus.GetPosition(minuteFraction)) - 17,
                        bus.Direction == 1 ? 84 : 117);
                    Bus clicked = bus;
                    body.MouseLeftButtonDown += (sender, args) => BusBox.SelectedItem = clicked;
                    RouteCanvas.Children.Add(body);
                    busVisuals.Add(bus, body);
                }
                body.Background = bus.DelayMinutes > 0 ? Brushes.IndianRed :
                    (bus.Direction == 1 ? Brushes.SteelBlue : Brushes.SeaGreen);
                body.ToolTip = bus.DisplayName + " — пассажиров " + bus.PassengerCount + "/" + Bus.Capacity +
                    (bus.DelayMinutes > 0 ? " — задержан" : "");
            }
            UpdateBusSelection();
        }

        private void UpdateBusSelection()
        {
            foreach (KeyValuePair<Bus, Border> pair in busVisuals)
            {
                bool selected = pair.Key == BusBox.SelectedItem;
                pair.Value.BorderThickness = new Thickness(selected ? 2 : 0);
                Panel.SetZIndex(pair.Value, selected ? 2 : 1);
            }
        }

        private void AnimateBuses(double elapsed)
        {
            foreach (KeyValuePair<Bus, Border> pair in busVisuals)
            {
                Bus bus = pair.Key;
                Border body = pair.Value;
                TranslateTransform transform = (TranslateTransform)body.RenderTransform;
                // Дробная координата между остановками меняется на каждом кадре.
                transform.X = StopX(bus.GetPosition(minuteFraction)) - 17;

                // На конечной плавно перестраиваемся на обратную полосу.
                double targetY = bus.Direction == 1 ? 84 : 117;
                double difference = targetY - transform.Y;
                double change = Math.Min(Math.Abs(difference), 120 * elapsed);
                transform.Y += Math.Sign(difference) * change;
            }
        }

        private Rectangle DrawRectangle(double x, double y, double width, double height, Brush color)
        {
            Rectangle rectangle = new Rectangle { Width = width, Height = height, Fill = color };
            Canvas.SetLeft(rectangle, x);
            Canvas.SetTop(rectangle, y);
            RouteCanvas.Children.Add(rectangle);
            return rectangle;
        }

        private TextBlock AddText(string text, double x, double y, double width, double size, Brush color)
        {
            TextBlock block = new TextBlock
            {
                Text = text,
                Width = width,
                FontSize = size,
                Foreground = color,
                TextAlignment = TextAlignment.Center
            };
            Canvas.SetLeft(block, x);
            Canvas.SetTop(block, y);
            RouteCanvas.Children.Add(block);
            return block;
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            base.OnClosing(e);
            if (e.Cancel) return;
            closing = true;
            StopRendering();
            if (api != null) api.Dispose();
        }

        protected override void OnClosed(EventArgs e)
        {
            StopRendering();
            base.OnClosed(e);
        }
    }
}
