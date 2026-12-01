namespace ShoppingListApp.Models;

public class Ingredient
{
    public string Name { get; set; } = "";
    public decimal Quantity { get; set; } = 1;
    public string Unit { get; set; } = "szt.";
    public string Category { get; set; } = "";

    public static Ingredient CreateIngredient(
        string name,
        decimal quantity,
        string unit,
        string categoryName)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new FormatException("Podaj nazwę składnika.");

        if (quantity <= 0)
            throw new FormatException("Ilość składnika musi być większa od zera.");

        if (string.IsNullOrWhiteSpace(unit))
            throw new FormatException("Podaj jednostkę składnika.");

        if (string.IsNullOrWhiteSpace(categoryName))
            throw new FormatException("Wybierz kategorię składnika.");

        return new Ingredient
        {
            Name = name.Trim(),
            Quantity = quantity,
            Unit = unit.Trim(),
            Category = categoryName.Trim()
        };
    }
}
