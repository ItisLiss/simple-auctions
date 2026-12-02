namespace SimpleAuctions.Rules;

public static class BidRules
{
    public static string? Validate(decimal amount)
    {
        if (amount <= 0)                              
            return "Amount must be greater than 0."; 

        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";

        return null;
    }
}