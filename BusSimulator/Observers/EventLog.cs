using System.Collections.ObjectModel;

namespace BusSimulator.Observers
{
    public class EventLog : IBusObserver // наблюдатель, отвечающий за журнал событий
    {
        public ObservableCollection<string> Entries { get; private set; } // коллекция записей, уведомляющая интерфейс об изменениях

        public EventLog()
        {
            Entries = new ObservableCollection<string>();
        }

        public void Update(BusEvent busEvent) // получение уведомления от автобуса. Записывает информацию о событии в журнал.
        {
            int time = 8 * 60 + busEvent.Minute; // переводим время
            string clock = string.Format("День {0}, {1:00}:{2:00}", time / 1440 + 1, time / 60 % 24, time % 60);
            Entries.Insert(0, clock + " | Автобус №" + busEvent.BusId + ": " + busEvent.Message); // добавляем новую запись в начало журнала
            if (Entries.Count > 200) // проверяем ограничение
                Entries.RemoveAt(Entries.Count - 1); // удаляем самую старую запись
        }
    }
}
