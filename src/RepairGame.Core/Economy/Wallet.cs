namespace RepairGame.Core.Economy;

public class Wallet
{
    public int Balance { get; private set; }
    
    public Wallet(int startingBalance)
    {
        if (startingBalance < 0)
            throw new ArgumentOutOfRangeException(nameof(startingBalance), "Balance cannot be negative.");

        Balance = startingBalance;
    }

    public bool CanAfford(int amount) => amount <= Balance;

    public void Earn(int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be positive.");

        Balance += amount;
    }

    public void Spend(int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be positive.");

        if (!CanAfford(amount))
            throw new InvalidOperationException("Not enough money.");

        Balance -= amount;

        
    }
    
}