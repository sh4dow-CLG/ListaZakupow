using System.Collections.ObjectModel;

namespace ShoppingListApp.Models;

public class Category
{
    public string Name { get; set; } = "";
    public ObservableCollection<Product> Products { get; } = new();
}
