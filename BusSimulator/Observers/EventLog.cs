using System.Collections.ObjectModel;

namespace BusSimulator.Observers
{
    public class EventLog : IBusObserver // наблюдатель, отвечающий за журнал событий
    {
        public ObservableCollection<string> Entries { get; private set; } // коллекция записей, уведомляющая интерфейс об изменениях

        public EventLog() // конструктор журнала
        {
            Entries = new ObservableCollection<string>(); // создаем пустой журнал событий
        }

        public void Update(BusEvent busEvent) // получение уведомления от автобуса
        {
            int time = 8 * 60 + busEvent.Minute; // переводим время моделирования в минуты от полуночи (начало в 08:00)
            string clock = string.Format("День {0}, {1:00}:{2:00}", time / 1440 + 1, time / 60 % 24, time % 60); // вычисляем день, часы и минуты (1440 минут в сутках)
            Entries.Insert(0, clock + " | Автобус №" + busEvent.BusId + ": " + busEvent.Message); // добавляем новую запись в начало журнала
            if (Entries.Count > 200) // проверяем ограничение размера журнала
                Entries.RemoveAt(Entries.Count - 1); // удаляем самую старую запись
        }
    }
}
