using System.Xml;
using ShoppingListApp.Controllers;
using ShoppingListApp.Models;

namespace ShoppingListApp.Views;

public partial class ShoppingListPage : ContentPage
{
    private readonly ShoppingListController controller = new();
    private bool loadAttempted;
    private bool isRefreshing;
    private string? categoryToExpand;
    private const string AllStores = "Wszystkie sklepy";
    private const string UnassignedStore = "Bez przypisanego sklepu";

    public ShoppingListPage()
    {
        InitializeComponent();
        BindableLayout.SetItemsSource(RecipeList, controller.Model.Recipes);
        BindableLayout.SetItemsSource(CategoryNames, controller.Model.Categories);
        BindableLayout.SetItemsSource(StoreNames, controller.Model.Stores);
        Sorting.SelectedIndex = 0;
        UpdateNavigation();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (loadAttempted)
        {
            Refresh();
            return;
        }

        loadAttempted = true;

        try
        {
            controller.Load();
            RefreshPickers();
            Refresh();
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or XmlException or FormatException)
        {
            PageContent.IsEnabled = false;
            await DisplayAlertAsync("Błąd odczytu", ex.Message, "OK");
        }
    }

    private void RefreshPickers()
    {
        isRefreshing = true;
        string? previousCategory = ProductCategory.SelectedItem as string;
        string previousFilter = SelectedStore.SelectedItem as string ?? AllStores;
        string previousProductStore = ProductStore.SelectedItem as string ?? UnassignedStore;
        var categoryNames = new List<string>();

        foreach (Category category in controller.Model.Categories)
        {
            categoryNames.Add(category.Name);
        }

        var filterStores = new List<string> { AllStores };
        var productStores = new List<string> { UnassignedStore };

        foreach (string store in controller.Model.Stores)
        {
            filterStores.Add(store);
            productStores.Add(store);
        }

        ProductCategory.ItemsSource = categoryNames;
        ProductCategory.SelectedItem = previousCategory;

        if (ProductCategory.SelectedIndex < 0 && categoryNames.Count > 0)
            ProductCategory.SelectedIndex = 0;
        SelectedStore.ItemsSource = filterStores;
        SelectedStore.SelectedItem = previousFilter;

        if (SelectedStore.SelectedIndex < 0)
            SelectedStore.SelectedIndex = 0;
        ProductStore.ItemsSource = productStores;
        ProductStore.SelectedItem = previousProductStore;

        if (ProductStore.SelectedIndex < 0)
            ProductStore.SelectedIndex = 0;
        isRefreshing = false;
    }

    private void Refresh()
    {
        if (ListPanel.IsVisible) RefreshCategories();
        if (ShoppingPanel.IsVisible) RefreshShoppingItems();
    }

    private void RefreshCategories()
    {
        var expanded = new Dictionary<string, bool>();

        foreach (CategoryView view in CategoryList.Children)
        {
            expanded[view.Category.Name] = view.IsExpanded;
        }

        CategoryList.Children.Clear();
        int productCount = 0;

        foreach (Category category in controller.Model.Categories)
        {
            if (category.Products.Count == 0)
                continue;
            bool isExpanded = true;
            if (expanded.ContainsKey(category.Name))
                isExpanded = expanded[category.Name];

            if (category.Name == categoryToExpand)
                isExpanded = true;
            var view = new CategoryView(category, controller, isExpanded);
            view.Changed += Product_Changed;
            CategoryList.Children.Add(view);
            productCount += category.Products.Count;
        }

        EmptyList.IsVisible = productCount == 0;
        categoryToExpand = null;
    }

    private void RefreshShoppingItems()
    {
        ShoppingItems.Children.Clear();
        string store = "";
        if (SelectedStore.SelectedIndex > 0)
            store = SelectedStore.SelectedItem as string ?? "";

        foreach (Product product in controller.GetShoppingItems(store, Sorting.SelectedIndex))
        {
            Category category = controller.GetProductCategory(product);
            var view = new ProductView(category, product, controller);
            view.Changed += Product_Changed;
            ShoppingItems.Children.Add(view);
        }

        if (ShoppingItems.Children.Count == 0)
            ShoppingItems.Children.Add(new Label { Text = "Brak produktów do kupienia dla wybranego sklepu." });
    }

    private async void DeleteRecipe_Clicked(object? sender, EventArgs e)
    {
        var button = (Button)sender!;
        var recipe = (Recipe)button.BindingContext;

        bool confirmed = await DisplayAlertAsync(
            "Usuwanie przepisu",
            $"Czy usunąć przepis „{recipe.Name}”?",
            "Usuń",
            "Anuluj");

        if (!confirmed)
            return;

        try
        {
            controller.DeleteRecipe(recipe);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await DisplayAlertAsync("Usuwanie przepisu", ex.Message, "OK");
        }
    }

    private void Product_Changed(object? sender, EventArgs e) => Refresh();

    private async void ShowPanel(VerticalStackLayout panel)
    {
        ListPanel.IsVisible = panel == ListPanel;
        ProductPanel.IsVisible = panel == ProductPanel;
        SettingsPanel.IsVisible = panel == SettingsPanel;
        ShoppingPanel.IsVisible = panel == ShoppingPanel;
        RecipesPanel.IsVisible = panel == RecipesPanel;
        Refresh();
        UpdateNavigation();
        await PageScroll.ScrollToAsync(0, 0, false);
    }

    private void UpdateNavigation()
    {
        SetTab(ListTab, ListPanel.IsVisible || ProductPanel.IsVisible);
        SetTab(StoreTab, ShoppingPanel.IsVisible);
        SetTab(RecipesTab, RecipesPanel.IsVisible);
        SetTab(SettingsTab, SettingsPanel.IsVisible);
    }

    private static void SetTab(Button button, bool selected)
    {
        button.BackgroundColor = selected ? Color.FromArgb("#F5F6F7") : Color.FromArgb("#A3B4C4");
        button.FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None;
        button.BorderWidth = selected ? 2 : 1;
        SemanticProperties.SetHint(button, selected ? "Bieżąca zakładka" : "Otwórz zakładkę");
    }

    private void List_Clicked(object sender, EventArgs e) => ShowPanel(ListPanel);
    private void Store_Clicked(object sender, EventArgs e)
    {
        RefreshPickers();
        ShowPanel(ShoppingPanel);
    }

    private void Recipes_Clicked(object sender, EventArgs e) => ShowPanel(RecipesPanel);

    private void FilterChanged(object sender, EventArgs e)
    {
        if (!isRefreshing && loadAttempted && controller.Model.CanSave && ShoppingPanel.IsVisible)
            RefreshShoppingItems();
    }

    private void OpenProduct_Clicked(object sender, EventArgs e)
    {
        RefreshPickers();
        ShowPanel(ProductPanel);
        ProductName.Focus();
    }

    private void CancelProduct_Clicked(object sender, EventArgs e) => ShowPanel(ListPanel);

    private void Settings_Clicked(object sender, EventArgs e) => ShowPanel(SettingsPanel);

    private async void DeleteCategory_Clicked(object? sender, EventArgs e)
    {
        var button = (Button)sender!;
        var category = (Category)button.BindingContext;
        string message = $"Czy usunąć kategorię „{category.Name}”?";

        if (category.Products.Count > 0)
            message += $"\nUsunięte zostaną także jej produkty. Liczba produktów: {category.Products.Count}.";

        bool confirmed = await DisplayAlertAsync(
            "Usuwanie kategorii",
            message,
            "Usuń",
            "Anuluj");

        if (!confirmed)
            return;

        try
        {
            controller.DeleteCategory(category);
            RefreshPickers();
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await DisplayAlertAsync("Usuwanie kategorii", ex.Message, "OK");
        }
    }

    private async void AddStore_Clicked(object sender, EventArgs e)
    {
        try
        {
            controller.AddStore(StoreName.Text ?? "");
            StoreName.Text = "";
            RefreshPickers();
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidOperationException or FormatException)
        {
            await DisplayAlertAsync("Sklep", ex.Message, "OK");
        }
    }

    private async void AddCategory_Clicked(object sender, EventArgs e)
    {
        try
        {
            string name = CategoryName.Text?.Trim() ?? "";
            controller.AddCategory(name);
            CategoryName.Text = "";
            RefreshPickers();
            ProductCategory.SelectedItem = name;
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidOperationException or FormatException)
        {
            await DisplayAlertAsync("Kategoria", ex.Message, "OK");
        }
    }

    private async void AddProduct_Clicked(object sender, EventArgs e)
    {
        if (!decimal.TryParse(ProductQuantity.Text, out decimal quantity))
        {
            await DisplayAlertAsync("Produkt", "Wpisz poprawną ilość.", "OK");
            ProductQuantity.Focus();
            return;
        }

        try
        {
            string store = "";
            if (ProductStore.SelectedIndex > 0)
                store = ProductStore.SelectedItem as string ?? "";
            controller.AddProduct(ProductName.Text ?? "", quantity, ProductUnit.Text ?? "",
                ProductCategory.SelectedItem as string ?? "", store, OptionalProduct.IsChecked);
            categoryToExpand = ProductCategory.SelectedItem as string;
            ProductName.Text = "";
            ProductQuantity.Text = "1";
            ProductStore.SelectedIndex = 0;
            OptionalProduct.IsChecked = false;
            ShowPanel(ListPanel);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidOperationException or FormatException)
        {
            await DisplayAlertAsync("Produkt", ex.Message, "OK");
        }
    }

    private async void OpenRecipeForm_Clicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new RecipeFormPage(controller));
    }

    private async void AddIngredients_Clicked(object? sender, EventArgs e)
    {
        var button = (Button)sender!;
        var recipe = (Recipe)button.BindingContext;
        bool confirmed = await DisplayAlertAsync(
            "Przepis",
            $"Dodać składniki przepisu „{recipe.Name}” do listy?",
            "Dodaj",
            "Anuluj");

        if (!confirmed)
            return;

        try
        {
            controller.AddIngredients(recipe);
            CategoryList.Children.Clear();
            RefreshPickers();
            ShowPanel(ListPanel);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidOperationException or FormatException)
        {
            await DisplayAlertAsync("Przepis", ex.Message, "OK");
        }
    }

    private async void Export_Clicked(object sender, EventArgs e)
    {
        try
        {
            string file = Path.Combine(FileSystem.Current.CacheDirectory, "shopping-list-export.xml");
            controller.Export(file);
            var request = new ShareFileRequest
            {
                Title = "Udostępnij listę zakupów",
                File = new ShareFile(file)
            };

            await Share.Default.RequestAsync(request);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await DisplayAlertAsync("Eksport", ex.Message, "OK");
        }
    }

    private async void Import_Clicked(object sender, EventArgs e)
    {
        try
        {
            var options = new PickOptions
            {
                PickerTitle = "Wybierz plik XML listy zakupów"
            };

            FileResult? selectedFile = await FilePicker.Default.PickAsync(options);
            if (selectedFile == null)
                return;
            string file = Path.Combine(FileSystem.Current.CacheDirectory, "shopping-list-import.xml");
            await using (Stream source = await selectedFile.OpenReadAsync())
            await using (Stream destination = File.Create(file))
            {
                await source.CopyToAsync(destination);
            }

            controller.Import(file);
            RefreshPickers();
            Refresh();
            await DisplayAlertAsync("Import", "Zaimportowano listę, przepisy i sklepy.", "OK");
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or XmlException or FormatException or InvalidOperationException)
        {
            await DisplayAlertAsync("Błąd importu", ex.Message, "OK");
        }
    }
}

