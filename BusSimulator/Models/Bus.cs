using System;
using System.Collections.Generic;
using BusSimulator.Observers;

namespace BusSimulator.Models
{
    // Автобус — субъект паттерна Observer.
    public class Bus // класс автобуса, который уведомляет наблюдателей
    {
        public const int Capacity = 20; // максимальная вместимость автобуса
        public const int TravelMinutes = 4; // время движения между соседними остановками (мин.)
        private readonly List<IBusObserver> observers = new List<IBusObserver>(); // список наблюдателей, подписанных на события автобуса
        private readonly List<Passenger> passengers = new List<Passenger>(); // список пассажиров внутри автобуса на данный момент
        private int progress; // кол-во минут, прошедших с начала движения к следующей остановке
        private int stopMinutes; // кол-во минут, оставшихся до отправления с остановки

        public int Id { get; private set; } // уникальный номер автобуса
        public int StopIndex { get; private set; } // индекс текущей или последней пройденной остановки
        public int Direction { get; private set; } // направление движения (1 - вправо, -1 - влево)
        public int DelayMinutes { get; private set; } // кол-во минут до окончания задержки
        public bool IsMoving { get; private set; } // находится ли автобус на перегоне (даже при задержке)
        public int PassengerCount { get { return passengers.Count; } } // текущее кол-во пассажиров в салоне
        public double Position // позиция автобуса без учета промежуточной анимации
        {
            get { return GetPosition(0); } // получаем координату на границе условной минуты
        }
        // Положение в долях расстояния между остановками.
        // fraction — прошедшая часть текущей условной минуты (от 0 до 1).
        public double GetPosition(double fraction) // расчет дробной позиции для плавного движения
        {
            double part = IsMoving && DelayMinutes == 0 ? Math.Max(0, Math.Min(1, fraction)) : 0; // учитываем дробную часть минуты (от 0 до 1), только если автобус едет без задержки
            return StopIndex + (IsMoving ? Direction * (progress + part) / TravelMinutes : 0); // прибавляем пройденную долю перегона к индексу остановки с учетом направления
        }

        public string DisplayName { get { return "Автобус №" + Id; } } // название автобуса для отображения в интерфейсе

        public Bus(int id) // конструктор автобуса
        {
            Id = id; // присваиваем номер автобуса
            Direction = 1; // начальное направление - к депо
        }

        public void Attach(IBusObserver observer) // подписка наблюдателя на события автобуса
        {
            if (!observers.Contains(observer)) observers.Add(observer); // добавляем наблюдателя, если он еще не подписан
        }

        public void Detach(IBusObserver observer) // отписка наблюдателя
        {
            observers.Remove(observer); // удаляем наблюдателя из списка подписчиков
        }

        private void Notify(BusEventType type, int minute, string message,
                            int count = 0, int totalWait = 0) // уведомление наблюдателей; количество пассажиров и суммарное ожидание необязательны
        {
            BusEvent busEvent = new BusEvent(type, minute, Id, message, count, totalWait); // создаем объект с данными произошедшего события
            foreach (IBusObserver observer in observers.ToArray()) // перебираем копию списка, чтобы подписка или отписка не нарушала перебор
                observer.Update(busEvent); // передаем событие каждому наблюдателю
        }

        public void Start(IList<BusStop> stops, int minute) // выход автобуса на маршрут
        {
            Notify(BusEventType.Added, minute, "вышел на маршрут"); // сообщаем наблюдателям о добавлении автобуса
            Arrive(stops, minute); // обрабатываем прибытие на текущую остановку
        }

        private void Arrive(IList<BusStop> stops, int minute) // обработка прибытия: остановка, высадка, разворот и посадка
        {
            IsMoving = false; // автобус остановился
            progress = 0; // обнуляем прогресс движения по перегону
            stopMinutes = 1; // устанавливаем стоянку на одну условную минуту
            BusStop stop = stops[StopIndex]; // получаем текущую остановку из списка
            Notify(BusEventType.Arrived, minute, "прибыл на остановку «" + stop.Name + "»"); // уведомляем о прибытии

            int delivered = 0; // счетчик высаженных пассажиров
            for (int i = passengers.Count - 1; i >= 0; i--) // идем с конца списка, чтобы при удалении не пропускать пассажиров
            {
                if (passengers[i].Destination == StopIndex) // проверяем, доехал ли пассажир до своей остановки
                {
                    passengers.RemoveAt(i); // высаживаем пассажира (удаляем из салона)
                    delivered++; // увеличиваем кол-во высаженных
                }
            }
            if (delivered > 0) // если хотя бы один пассажир вышел
                Notify(BusEventType.Delivered, minute, "вышло пассажиров: " + delivered, delivered); // передаем наблюдателям кол-во доставленных пассажиров

            // На конечной автобус разворачивается.
            if (StopIndex == 0) Direction = 1; // на вокзале направляем автобус к депо
            else if (StopIndex == stops.Count - 1) Direction = -1; // на последней остановке разворачиваем к вокзалу
            Board(stop, minute); // сажаем пассажиров с учетом нового направления
        }

        private void Board(BusStop stop, int minute) // посадка ожидающих пассажиров в автобус
        {
            int count = 0; // кол-во пассажиров, севших за эту посадку
            int totalWait = 0; // суммарное время ожидания севших пассажиров
            // Берем ожидающих в порядке появления, только в нужном направлении.
            for (int i = 0; i < stop.Waiting.Count && passengers.Count < Capacity;) // перебираем очередь, пока есть ожидающие и свободные места в салоне
            {
                Passenger passenger = stop.Waiting[i]; // берем очередного ожидающего пассажира
                if ((passenger.Destination - StopIndex) * Direction > 0) // проверяем, находится ли остановка назначения по направлению движения
                {
                    passengers.Add(passenger); // добавляем пассажира в салон
                    stop.Waiting.RemoveAt(i); // удаляем из очереди; следующий пассажир смещается на этот же индекс
                    count++; // увеличиваем счетчик севших пассажиров
                    totalWait += minute - passenger.ArrivalMinute; // прибавляем время ожидания этого пассажира
                }
                else i++; // если пассажиру не по пути, переходим к следующему в очереди
            }
            if (count > 0) // если посадили хотя бы одного пассажира
                Notify(BusEventType.Boarded, minute, "село пассажиров: " + count, count, totalWait); // уведомляем о посадке и передаем данные для расчета среднего ожидания
        }

        public bool AddDelay(int minutes, int minute) // создание задержки на заданное кол-во минут
        {
            if (minutes <= 0 || DelayMinutes > 0) return false; // отклоняем некорректную задержку или повторную задержку уже задержанного автобуса
            DelayMinutes = minutes; // устанавливаем длительность задержки
            Notify(BusEventType.Delayed, minute, "задержка на " + minutes + " мин."); // уведомляем наблюдателей о задержке
            return true; // задержка успешно создана
        }

        public void Tick(IList<BusStop> stops, int minute, Random random) // обработка одной условной минуты работы автобуса
        {
            if (DelayMinutes > 0) // если автобус задержан
            {
                DelayMinutes--; // уменьшаем оставшееся время задержки на минуту
                if (DelayMinutes == 0) // проверяем, закончилась ли задержка
                    Notify(BusEventType.Resumed, minute, "задержка закончилась"); // сообщаем об окончании задержки
                return; // завершаем обработку этой минуты без дальнейших действий
            }
            if (!IsMoving) // если автобус стоит на остановке
            {
                Board(stops[StopIndex], minute); // забираем пассажиров, появившихся за время стоянки
                stopMinutes--; // уменьшаем оставшееся время стоянки
                if (stopMinutes <= 0) // если пора отправляться
                {
                    IsMoving = true; // переводим автобус в состояние движения
                    Notify(BusEventType.Departed, minute, "отправился к остановке «" +
                        stops[StopIndex + Direction].Name + "»"); // уведомляем об отправлении к следующей остановке
                }
                return; // завершаем обработку этой минуты без дальнейших действий
            }

            progress++; // увеличиваем время движения по перегону на минуту
            if (progress >= TravelMinutes) // если автобус проехал весь перегон
            {
                StopIndex += Direction; // переходим к следующей остановке с учетом направления
                Arrive(stops, minute); // обрабатываем прибытие на текущую остановку
            }
            // Случайная задержка на перегоне: 3% после очередной минуты движения.
            else if (random.Next(100) < 3) // если еще едем, проверяем случайную задержку с вероятностью 3%
            {
                AddDelay(random.Next(2, 5), minute); // создаем задержку случайной длительности от 2 до 4 минут
            }
        }
    }
}
