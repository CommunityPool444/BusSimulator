using System.Collections.Generic;

namespace BusSimulator.Models
{
    public class BusStop // класс автобусной остановки
    {
        public string Name { get; private set; } // название остановки
        public List<Passenger> Waiting { get; private set; } // список пассажиров, ожидающих автобус на остановке

        public BusStop(string name) // конструктор остановки
        {
            Name = name; // сохраняем название остановки
            Waiting = new List<Passenger>(); // создаем пустой список ожидающих пассажиров
        }
    }
}
