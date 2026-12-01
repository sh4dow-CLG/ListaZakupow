using ShoppingListApp.Models;

namespace ShoppingListApp.Controllers;

// Coordinates views and the model and saves changes.
public class ShoppingListController
{
    private const int SortByName = 1;
    private const int SortByQuantity = 2;

    public ShoppingList Model { get; } = new();

    public void Load()
    {
        Model.Load();
        Model.Save();
    }

    public void AddCategory(string name)
    {
        name = name.Trim();
        if (name.Length == 0 || FindCategory(name) != null)
            throw new FormatException("Podaj nową, unikalną nazwę kategorii.");
        var category = new Category { Name = name };
        Model.Categories.Add(category);

        try
        {
            Model.Save();
        }
        catch
        {
            Model.Categories.Remove(category);
            throw;
        }
    }

    public void DeleteCategory(Category category)
    {
        int index = Model.Categories.IndexOf(category);

        if (index < 0)
            return;

        Model.Categories.RemoveAt(index);

        try
        {
            Model.Save();
        }
        catch
        {
            Model.Categories.Insert(index, category);
            throw;
        }
    }

    public void AddStore(string name)
    {
        name = name.Trim();
        if (name.Length == 0 || Model.Stores.Contains(name, StringComparer.OrdinalIgnoreCase))
            throw new FormatException("Podaj nową, unikalną nazwę sklepu.");
        Model.Stores.Add(name);

        try
        {
            Model.Save();
        }
        catch
        {
            Model.Stores.Remove(name);
            throw;
        }
    }

    private Category? FindCategory(string name)
    {
        foreach (Category category in Model.Categories)
        {
            if (category.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                return category;
        }

        return null;
    }

    public Category GetProductCategory(Product product)
    {
        foreach (Category category in Model.Categories)
        {
            if (category.Products.Contains(product))
                return category;
        }

        throw new InvalidOperationException("Produkt nie należy do żadnej kategorii.");
    }

    public void AddProduct(
        string name,
        decimal quantity,
        string unit,
        string categoryName,
        string storeName,
        bool optional)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new FormatException("Podaj nazwę produktu.");

        if (string.IsNullOrWhiteSpace(unit))
            throw new FormatException("Podaj jednostkę produktu.");

        if (quantity <= 0)
            throw new FormatException("Ilość produktu musi być większa od zera.");
        storeName = storeName.Trim();

        Category? selectedCategory = FindCategory(categoryName);

        if (selectedCategory == null)
            throw new FormatException("Wybierz istniejącą kategorię.");

        if (storeName.Length > 0 && !Model.Stores.Contains(storeName, StringComparer.OrdinalIgnoreCase))
            throw new FormatException("Wybierz sklep dodany w ustawieniach.");
        var product = new Product
        {
            Name = name.Trim(),
            Quantity = quantity,
            Unit = unit.Trim(),
            Store = storeName,
            Optional = optional
        };
        selectedCategory.Products.Add(product);

        try
        {
            Model.Save();
        }
        catch
        {
            selectedCategory.Products.Remove(product);
            throw;
        }
    }

    public void ChangeQuantity(Product product, decimal quantity)
    {
        if (quantity <= 0)
            throw new FormatException("Ilość musi być większa od zera.");
        decimal previousQuantity = product.Quantity;
        product.Quantity = quantity;

        try
        {
            Model.Save();
        }
        catch
        {
            product.Quantity = previousQuantity;
            throw;
        }
    }

    public void ChangePurchased(Product product, bool purchased)
    {
        bool previousState = product.Purchased;
        product.Purchased = purchased;

        try
        {
            Model.Save();
        }
        catch
        {
            product.Purchased = previousState;
            throw;
        }
    }

    public void DeleteProduct(Category category, Product product)
    {
        int index = category.Products.IndexOf(product);
        if (index < 0)
            return;
        category.Products.RemoveAt(index);

        try
        {
            Model.Save();
        }
        catch
        {
            category.Products.Insert(index, product);
            throw;
        }
    }

    public List<Product> GetShoppingItems(string store, int sorting)
    {
        List<Product> products = GetUnpurchasedProducts(store);
        var nameComparer = StringComparer.CurrentCultureIgnoreCase;

        if (sorting == SortByName)
            return products.OrderBy(product => product.Name, nameComparer).ToList();

        if (sorting == SortByQuantity)
            return products.OrderBy(product => product.Quantity)
                .ThenBy(product => product.Name, nameComparer).ToList();

        return products;
    }

    private List<Product> GetUnpurchasedProducts(string store)
    {
        var products = new List<Product>();
        var nameComparer = StringComparer.CurrentCultureIgnoreCase;

        var categories = Model.Categories.OrderBy(category => category.Name, nameComparer);

        foreach (Category category in categories)
        {
            var categoryProducts = category.Products.OrderBy(product => product.Name, nameComparer);

            foreach (Product product in categoryProducts)
            {
                if (product.Purchased)
                    continue;

                if (!string.IsNullOrEmpty(store) &&
                    !string.Equals(product.Store, store, StringComparison.CurrentCultureIgnoreCase))
                    continue;

                products.Add(product);
            }
        }

        return products;
    }

    public void DeleteRecipe(Recipe recipe)
    {
        int index = Model.Recipes.IndexOf(recipe);

        if (index < 0)
            return;

        Model.Recipes.RemoveAt(index);

        try
        {
            Model.Save();
        }
        catch
        {
            Model.Recipes.Insert(index, recipe);
            throw;
        }
    }

    public void AddRecipe(string name, string description, List<Ingredient> ingredients)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new FormatException("Podaj nazwę przepisu.");

        if (ingredients.Count == 0)
            throw new FormatException("Dodaj przynajmniej jeden składnik.");

        var recipe = new Recipe
        {
            Name = name.Trim(),
            Description = description.Trim()
        };

        foreach (Ingredient ingredient in ingredients)
        {
            Category? category = FindCategory(ingredient.Category);

            if (category == null)
                throw new FormatException("Wybierz kategorię składnika dodaną w ustawieniach.");

            Ingredient savedIngredient = Ingredient.CreateIngredient(
                ingredient.Name,
                ingredient.Quantity,
                ingredient.Unit,
                category.Name);

            recipe.Ingredients.Add(savedIngredient);
        }

        Model.Recipes.Add(recipe);

        try
        {
            Model.Save();
        }
        catch
        {
            Model.Recipes.Remove(recipe);
            throw;
        }
    }

    public void AddIngredients(Recipe recipe)
    {
        var createdProducts = new List<(Category Category, Product Product)>();
        var newCategories = new List<Category>();

        try
        {
            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                Category? category = FindCategory(ingredient.Category);
                if (category == null)
                {
                    category = new Category { Name = ingredient.Category };
                    Model.Categories.Add(category);
                    newCategories.Add(category);
                }

                var product = new Product
                {
                    Name = ingredient.Name,
                    Quantity = ingredient.Quantity,
                    Unit = ingredient.Unit
                };
                category.Products.Add(product);
                createdProducts.Add((category, product));
            }

            Model.Save();
        }
        catch
        {
            foreach (var (category, product) in createdProducts)
            {
                category.Products.Remove(product);
            }

            foreach (Category category in newCategories)
            {
                Model.Categories.Remove(category);
            }

            throw;
        }
    }

    public void Export(string file) => Model.SaveToFile(file);

    public void Import(string file)
    {
        Model.LoadFromFile(file);

        try
        {
            Model.Save();
        }
        catch
        {
            string savedFile = Path.Combine(FileSystem.Current.AppDataDirectory, "shopping-list.xml");
            Model.LoadFromFile(savedFile);
            throw;
        }
    }
}
