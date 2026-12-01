namespace ShoppingListApp.Models;

public class Product
{
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "szt.";
    public decimal Quantity { get; set; } = 1;
    public bool Purchased { get; set; }
    public bool Optional { get; set; }
    public string Store { get; set; } = "";
}
