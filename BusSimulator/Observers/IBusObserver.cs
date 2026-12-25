namespace BusSimulator.Observers
{
    // Общий интерфейс наблюдателей (паттерн Observer).
    public interface IBusObserver // общий контракт для всех наблюдателей автобуса
    {
        void Update(BusEvent busEvent); // метод, который вызывается при получении события от автобуса
    }
}
