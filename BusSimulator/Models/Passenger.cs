namespace BusSimulator.Models
{
    public class Passenger // класс пассажира
    {
        public int Destination { get; private set; } // индекс остановки назначения пассажира
        public int ArrivalMinute { get; private set; } // минута появления пассажира на остановке

        public Passenger(int destination, int arrivalMinute) // конструктор пассажира
        {
            Destination = destination; // сохраняем остановку назначения
            ArrivalMinute = arrivalMinute; // сохраняем время появления для подсчета ожидания
        }
    }
}
