// Order is the data for one order. It is a record, so it cannot change after creation.
// To change a status, create a new Order with the "with" expression.
// CustomerName must always have a value. DiscountCode can be null.
// Status is an enum, not a string: a typo cannot become a new status,
// and a switch on it can be checked by the compiler (see note 06).
public enum OrderStatus
{
    Created,
    Paid,
    Shipped,
    Cancelled
}

public sealed record Order(
    int Id,
    string CustomerName,
    decimal Total,
    OrderStatus Status,
    string? DiscountCode,
    bool IsPaid)
{
    // The final total after the discount code is applied.
    // A null code means no discount.
    public decimal FinalTotal => DiscountCode switch
    {
        "SAVE10" => Total * 0.90m,
        "SAVE20" => Total * 0.80m,
        _ => Total
    };
}
