namespace BusSimulator.Observers
{
    public enum BusEventType // перечисление возможных типов событий автобуса
    {
        Added, Arrived, Boarded, Delivered, Departed, Delayed, Resumed // добавление, прибытие, посадка, высадка, отправление, задержка, окончание задержки
    }

    public class BusEvent // объект с данными события, передаваемый наблюдателям
    {
        public BusEventType Type { get; private set; } // тип произошедшего события
        public int Minute { get; private set; } // условная минута, в которую произошло событие
        public int BusId { get; private set; } // номер автобуса, отправившего событие
        public string Message { get; private set; } // текст события для журнала
        public int Count { get; private set; } // кол-во севших или вышедших пассажиров
        public int TotalWait { get; private set; } // суммарное время ожидания севших пассажиров

        public BusEvent(BusEventType type, int minute, int busId, string message,
                        int count = 0, int totalWait = 0) // конструктор события; количество пассажиров и время ожидания по умолчанию равны нулю
        {
            Type = type; // сохраняем тип события
            Minute = minute; // сохраняем время события
            BusId = busId; // сохраняем номер автобуса
            Message = message; // сохраняем текст сообщения
            Count = count; // сохраняем количество пассажиров
            TotalWait = totalWait; // сохраняем суммарное время ожидания
        }
    }
}
