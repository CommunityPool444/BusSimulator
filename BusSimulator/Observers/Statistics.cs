namespace BusSimulator.Observers
{
    public class Statistics : IBusObserver // наблюдатель, отвечающий за сбор статистики
    {
        public int Boarded { get; private set; } // общее кол-во пассажиров, севших в автобусы
        public int Delivered { get; private set; } // общее кол-во пассажиров, доехавших до назначения
        public int Delays { get; private set; } // общее кол-во произошедших задержек
        public long TotalWait { get; private set; } // суммарное время ожидания всех севших пассажиров (long для больших значений)

        public double AverageWait // среднее время ожидания среди севших пассажиров
        {
            get { return Boarded == 0 ? 0 : (double)TotalWait / Boarded; } // если никто не сел, возвращаем 0; иначе делим суммарное ожидание на кол-во севших
        }

        public void Update(BusEvent busEvent) // получение события от автобуса и обновление статистики. Подсчитывает пассажиров, задержки и время ожидания.
        {
            switch (busEvent.Type) // выбираем действие в зависимости от типа события
            {
                case BusEventType.Boarded: // событие посадки пассажиров
                    Boarded += busEvent.Count; // прибавляем кол-во севших пассажиров
                    TotalWait += busEvent.TotalWait; // прибавляем их суммарное время ожидания
                    break; // завершаем обработку текущего типа события
                case BusEventType.Delivered: // событие высадки пассажиров
                    Delivered += busEvent.Count; // прибавляем кол-во доставленных пассажиров
                    break; // завершаем обработку текущего типа события
                case BusEventType.Delayed: // событие возникновения задержки
                    Delays++; // увеличиваем счетчик задержек
                    break; // завершаем обработку текущего типа события
            }
        }
    }
}
