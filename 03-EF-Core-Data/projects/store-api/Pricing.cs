// Small, pure price math for the store API. No database, no I/O,
// so I can unit-test it without starting the API.
public static class Pricing
{
    // One line total: unit price times quantity.
    public static decimal LineTotal(decimal unitPrice, int quantity)
        => unitPrice * quantity;

    // 10% off when the total reaches 200 or more. Below 200, no discount.
    public static decimal ApplyDiscount(decimal total)
        => total >= 200m ? total * 0.9m : total;
}
