namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.InvoiceItem in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class InvoiceItem
{
    public long InvoiceItemId { get; set; }
    public long InvoiceId { get; set; }
    public string ItemType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
}
