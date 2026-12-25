using System;
using System.Collections.Generic;
using BusSimulator.Models;
using BusSimulator.Observers;

namespace BusSimulator.Simulation
{
    public class BusSimulation // главный класс моделирования всего автобусного маршрута
    {
        private readonly Random random = new Random(); // генератор случайных чисел для пассажиров и задержек
        private int nextBusId = 1; // номер следующего добавляемого автобуса
        public const int MaxBuses = 12; // максимальное кол-во автобусов на маршруте
        public List<BusStop> Stops { get; private set; } // список всех остановок маршрута
        public List<Bus> Buses { get; private set; } // список автобусов на маршруте
        public Statistics Statistics { get; private set; } // общий наблюдатель для сбора статистики
        public EventLog Log { get; private set; } // общий наблюдатель для записи событий в журнал
        public int Minute { get; private set; } // кол-во условных минут с начала моделирования
        public int GeneratedPassengers { get; private set; } // общее кол-во созданных пассажиров
        public int MaxNewPassengers { get; set; } // максимум новых пассажиров на одной остановке за минуту

        public BusSimulation() // конструктор симуляции, создание начального состояния
        {
            Stops = new List<BusStop> // создаем список остановок в порядке следования
            {
                new BusStop("Вокзал"), new BusStop("Парк"), new BusStop("Школа"),
                new BusStop("Центр"), new BusStop("Рынок"), new BusStop("Депо")
            };
            Buses = new List<Bus>(); // создаем пустой список автобусов
            Statistics = new Statistics(); // создаем наблюдателя для статистики
            Log = new EventLog(); // создаем наблюдателя для журнала
            MaxNewPassengers = 1; // по умолчанию на каждой остановке появляется от 0 до 1 пассажира за минуту
            // В начале моделирования на маршруте ровно один автобус.
            AddBus(); // создаем единственный начальный автобус
        }

        public Bus AddBus() // добавление автобуса на маршрут
        {
            if (Buses.Count >= MaxBuses) return null; // если достигнут предел автобусов, новый автобус не создаем
            Bus bus = new Bus(nextBusId++); // создаем автобус с уникальным номером и увеличиваем номер для следующего
            bus.Attach(Statistics); // подписываем статистику на события автобуса
            bus.Attach(Log); // подписываем журнал на события автобуса
            Buses.Add(bus); // добавляем автобус в общий список
            bus.Start(Stops, Minute); // выводим автобус на маршрут и обрабатываем начальную остановку
            return bus; // возвращаем созданный автобус
        }

        public void Tick() // моделирование одной условной минуты работы маршрута
        {
            Minute++; // увеличиваем время моделирования на минуту
            for (int i = 0; i < Stops.Count; i++) // перебираем все остановки
            {
                int count = random.Next(MaxNewPassengers + 1); // случайное кол-во новых пассажиров от 0 до заданного максимума включительно
                for (int j = 0; j < count; j++) // создаем нужное кол-во пассажиров на текущей остановке
                {
                    int destination = random.Next(Stops.Count - 1); // случайно выбираем индекс из диапазона на одну остановку меньше общего
                    if (destination >= i) destination++; // пропускаем индекс текущей остановки, чтобы пассажир ехал в другое место
                    Stops[i].Waiting.Add(new Passenger(destination, Minute)); // создаем пассажира и добавляем его в очередь текущей остановки
                    GeneratedPassengers++; // увеличиваем общее кол-во созданных пассажиров
                }
            }
            foreach (Bus bus in Buses) // перебираем все автобусы на маршруте
                bus.Tick(Stops, Minute, random); // обрабатываем одну минуту работы каждого автобуса

        }

        public int WaitingCount // общее кол-во пассажиров, ожидающих на всех остановках
        {
            get
            {
                int count = 0; // счетчик ожидающих пассажиров
                foreach (BusStop stop in Stops) count += stop.Waiting.Count; // суммируем кол-во ожидающих на каждой остановке
                return count; // возвращаем общее кол-во ожидающих
            }
        }
    }
}
