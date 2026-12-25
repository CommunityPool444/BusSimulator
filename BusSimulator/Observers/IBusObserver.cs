namespace BusSimulator.Observers
{
    // Общий интерфейс наблюдателей
    public interface IBusObserver
    {
        void Update(BusEvent busEvent); // метод, который вызывается при получении события от автобуса
    }
}
