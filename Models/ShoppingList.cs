using System.Collections.ObjectModel;
using System.Globalization;
using System.Xml.Linq;

namespace ShoppingListApp.Models;

public class ShoppingList
{
    public ObservableCollection<Category> Categories { get; } = new();
    public ObservableCollection<Recipe> Recipes { get; } = new();
    public ObservableCollection<string> Stores { get; } = new();
    public bool CanSave { get; private set; }
    private readonly string filePath = Path.Combine(FileSystem.Current.AppDataDirectory, "shopping-list.xml");

    public void Load()
    {
        CanSave = false;
        string sourceFile = filePath;
        if (!File.Exists(sourceFile))
            sourceFile = Path.Combine(FileSystem.Current.AppDataDirectory, "lista-zakupow.xml");

        if (!File.Exists(sourceFile))
        {
            string[] defaultCategories =
            {
                "Pieczywo",
                "Nabiał",
                "Mięso i ryby",
                "Warzywa i owoce",
                "Napoje",
                "Słodycze",
                "Przetwory",
                "Chemia"
            };

            foreach (string name in defaultCategories)
            {
                Categories.Add(new Category { Name = name });
            }

            AddDefaultStores();

            AddDefaultRecipes();
            CanSave = true;
            return;
        }

        LoadFromFile(sourceFile);
    }

    public void LoadFromFile(string file)
    {
        XDocument document = XDocument.Load(file);
        ConvertLegacyXml(document);

        XElement root = document.Root ?? throw new FormatException("W pliku brakuje listy zakupów.");
        if (root.Name != "ShoppingListApp")
            throw new FormatException("Wybrany plik nie zawiera listy zakupów.");

        List<Category> categories = ReadCategories(root);
        List<Recipe> recipes = ReadRecipes(root);
        List<string> stores = ReadStores(root, categories);

        Stores.Clear();

        foreach (string store in stores)
        {
            Stores.Add(store);
        }

        Categories.Clear();

        foreach (Category category in categories)
        {
            Categories.Add(category);
        }

        Recipes.Clear();

        foreach (Recipe recipe in recipes)
        {
            Recipes.Add(recipe);
        }

        AddDefaultStores();
        CanSave = true;
    }

    private static void ConvertLegacyXml(XDocument document)
    {
        if (document.Root?.Name == "ListaZakupow")
        {
            var legacyNames = new Dictionary<string, string>
            {
                ["ListaZakupow"] = "ShoppingListApp",
                ["Kategorie"] = "Categories",
                ["Kategoria"] = "Category",
                ["Produkt"] = "Product",
                ["Nazwa"] = "Name",
                ["Jednostka"] = "Unit",
                ["Ilość"] = "Quantity",
                ["Kupiony"] = "Purchased",
                ["Opcjonalny"] = "Optional",
                ["Sklep"] = "Store",
                ["Przepisy"] = "Recipes",
                ["Przepis"] = "Recipe",
                ["Skladnik"] = "Ingredient"
            };

            foreach (XElement element in document.Root.DescendantsAndSelf())
            {
                if (legacyNames.TryGetValue(element.Name.LocalName, out string? englishName))
                    element.Name = englishName;
            }
        }
    }

    private static List<Category> ReadCategories(XElement root)
    {
        var categories = new List<Category>();
        XElement categorySection = root.Element("Categories")
            ?? throw new FormatException("W pliku brakuje sekcji kategorii.");

        foreach (XElement element in categorySection.Elements("Category"))
        {
            string name = ReadField(element, "Name");

            foreach (Category existingCategory in categories)
            {
                if (existingCategory.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    throw new FormatException("Plik zawiera powtórzoną kategorię.");
            }

            var category = new Category { Name = name };

            foreach (XElement productElement in element.Elements("Product"))
            {
                var product = new Product
                {
                    Name = ReadField(productElement, "Name"),
                    Unit = ReadField(productElement, "Unit"),
                    Quantity = ReadQuantity(productElement, "Quantity"),
                    Purchased = ReadFlag(productElement, "Purchased"),
                    Optional = ReadFlag(productElement, "Optional"),
                    Store = productElement.Element("Store")?.Value.Trim() ?? ""
                };

                category.Products.Add(product);
            }

            categories.Add(category);
        }

        return categories;
    }

    private static List<Recipe> ReadRecipes(XElement root)
    {
        var recipes = new List<Recipe>();

        var recipeElements = root.Element("Recipes")?.Elements("Recipe")
            ?? Enumerable.Empty<XElement>();

        foreach (XElement element in recipeElements)
        {
            var recipe = new Recipe
            {
                Name = ReadField(element, "Name"),
                Description = element.Element("Description")?.Value.Trim() ?? ""
            };

            foreach (XElement ingredientElement in element.Elements("Ingredient"))
            {
                Ingredient ingredient = Ingredient.CreateIngredient(
                    ReadField(ingredientElement, "Name"),
                    ReadQuantity(ingredientElement, "Quantity"),
                    ReadField(ingredientElement, "Unit"),
                    ReadField(ingredientElement, "Category"));

                recipe.Ingredients.Add(ingredient);
            }

            recipes.Add(recipe);
        }

        return recipes;
    }

    private static List<string> ReadStores(XElement root, List<Category> categories)
    {
        var stores = new List<string>();

        var storeElements = root.Element("Stores")?.Elements("Store")
            ?? Enumerable.Empty<XElement>();

        foreach (XElement element in storeElements)
        {
            string name = element.Value.Trim();
            if (name.Length == 0 || stores.Contains(name, StringComparer.OrdinalIgnoreCase))
                throw new FormatException("Plik zawiera pustą lub powtórzoną nazwę sklepu.");
            stores.Add(name);
        }

        foreach (Category category in categories)
        {
            foreach (Product product in category.Products)
            {
                if (product.Store.Length > 0 && !stores.Contains(product.Store, StringComparer.OrdinalIgnoreCase))
                    stores.Add(product.Store);
            }
        }

        return stores;
    }

    private static string ReadField(XElement element, string name)
    {
        string? value = element.Element(name)?.Value.Trim();
        if (string.IsNullOrWhiteSpace(value))
            throw new FormatException("Brak wymaganego pola w pliku.");
        return value;
    }

    private static decimal ReadQuantity(XElement element, string name)
    {
        string text = ReadField(element, name);
        bool isNumber = decimal.TryParse(
            text,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out decimal quantity);

        if (!isNumber || quantity <= 0)
            throw new FormatException("Ilość musi być większa od zera.");
        return quantity;
    }

    private static bool ReadFlag(XElement element, string name)
    {
        if (!bool.TryParse(ReadField(element, name), out bool value))
            throw new FormatException("Niepoprawna wartość pola w pliku.");
        return value;
    }

    public void Save() => SaveToFile(filePath);

    public void SaveToFile(string file)
    {
        if (!CanSave)
            throw new InvalidOperationException("Odczyt danych nie powiódł się. Zapis został zablokowany.");
        var root = new XElement("ShoppingListApp");
        var categories = new XElement("Categories");

        foreach (Category category in Categories)
        {
            var categoryElement = new XElement("Category", new XElement("Name", category.Name));

            foreach (Product product in category.Products)
            {
                categoryElement.Add(new XElement("Product",
                    new XElement("Name", product.Name),
                    new XElement("Unit", product.Unit),
                    new XElement("Quantity", product.Quantity.ToString(CultureInfo.InvariantCulture)),
                    new XElement("Purchased", product.Purchased),
                    new XElement("Optional", product.Optional),
                    new XElement("Store", product.Store)));
            }

            categories.Add(categoryElement);
        }

        var recipes = new XElement("Recipes");

        foreach (Recipe recipe in Recipes)
        {
            var recipeElement = new XElement("Recipe",
                new XElement("Name", recipe.Name),
                new XElement("Description", recipe.Description));

            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                recipeElement.Add(new XElement("Ingredient",
                    new XElement("Name", ingredient.Name),
                    new XElement("Quantity", ingredient.Quantity.ToString(CultureInfo.InvariantCulture)),
                    new XElement("Unit", ingredient.Unit),
                    new XElement("Category", ingredient.Category)));
            }

            recipes.Add(recipeElement);
        }

        var stores = new XElement("Stores");

        foreach (string store in Stores)
        {
            stores.Add(new XElement("Store", store));
        }

        root.Add(categories, recipes, stores);
        var document = new XDocument(root);
        string temporaryFile = file + ".tmp";
        document.Save(temporaryFile);
        File.Move(temporaryFile, file, true);
    }

    private void AddDefaultStores()
    {
        string[] defaultStores = { "Lidl", "Biedronka", "Kaufland", "Żabka" };

        foreach (string store in defaultStores)
        {
            if (!Stores.Contains(store, StringComparer.OrdinalIgnoreCase))
                Stores.Add(store);
        }
    }

    private void AddDefaultRecipes()
    {
        var oatmeal = new Recipe
        {
            Name = "Owsianka z bananem",
            Description = "Jedna porcja. Ugotuj płatki na mleku i dodaj pokrojonego banana."
        };

        oatmeal.Ingredients.Add(Ingredient.CreateIngredient(
            "Płatki owsiane", 0.05m, "kg", "Przetwory"));
        oatmeal.Ingredients.Add(Ingredient.CreateIngredient(
            "Mleko", 0.2m, "l", "Nabiał"));
        oatmeal.Ingredients.Add(Ingredient.CreateIngredient(
            "Banan", 1, "szt.", "Warzywa i owoce"));

        var cake = new Recipe
        {
            Name = "Ciasto jogurtowe",
            Description = "Wymieszaj składniki i przełóż do formy. " +
                "Piecz w 180°C przez około 35 do 40 minut, do suchego patyczka."
        };

        cake.Ingredients.Add(Ingredient.CreateIngredient(
            "Mąka pszenna", 0.25m, "kg", "Przetwory"));
        cake.Ingredients.Add(Ingredient.CreateIngredient(
            "Jogurt naturalny", 0.15m, "kg", "Nabiał"));
        cake.Ingredients.Add(Ingredient.CreateIngredient(
            "Jajka", 3, "szt.", "Nabiał"));
        cake.Ingredients.Add(Ingredient.CreateIngredient(
            "Cukier", 0.15m, "kg", "Słodycze"));
        cake.Ingredients.Add(Ingredient.CreateIngredient(
            "Olej", 0.08m, "l", "Przetwory"));
        cake.Ingredients.Add(Ingredient.CreateIngredient(
            "Proszek do pieczenia", 0.01m, "kg", "Przetwory"));

        Recipes.Add(oatmeal);
        Recipes.Add(cake);
    }
}

