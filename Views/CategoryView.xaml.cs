using ShoppingListApp.Controllers;
using ShoppingListApp.Models;

namespace ShoppingListApp.Views;

public partial class CategoryView : ContentView
{
    public Category Category { get; }
    public bool IsExpanded => Products.IsVisible;
    public event EventHandler? Changed;

    public CategoryView(Category category, ShoppingListController controller, bool expanded)
    {
        InitializeComponent();
        Category = category;
        Products.IsVisible = expanded;
        var products = category.Products
            .OrderBy(product => product.Purchased)
            .ThenBy(product => product.Name, StringComparer.CurrentCultureIgnoreCase);

        foreach (Product product in products)
        {
            var view = new ProductView(category, product, controller);
            view.Changed += Product_Changed;
            Products.Children.Add(view);
        }

        UpdateHeader();
    }

    private void Header_Clicked(object sender, EventArgs e)
    {
        Products.IsVisible = !Products.IsVisible;
        UpdateHeader();
    }

    private void UpdateHeader()
    {
        string action = IsExpanded ? "Zwiń" : "Rozwiń";
        CategoryHeader.Text = $"{Category.Name} ({Category.Products.Count}) · {action}";
        string description = $"{action} produkty w kategorii {Category.Name}. " +
            $"Liczba produktów: {Category.Products.Count}.";

        SemanticProperties.SetDescription(CategoryHeader, description);
    }

    private void Product_Changed(object? sender, EventArgs e) => Changed?.Invoke(this, EventArgs.Empty);
}
