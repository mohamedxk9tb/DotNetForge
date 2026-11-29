// Order is the data for one order. It is a record, so it cannot change after creation.
// To change a status, create a new Order with the "with" expression.
// CustomerName must always have a value. DiscountCode can be null.
public sealed record Order(
    int Id,
    string CustomerName,
    decimal Total,
    string Status,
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
