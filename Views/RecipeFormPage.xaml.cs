using System.Collections.ObjectModel;
using ShoppingListApp.Controllers;
using ShoppingListApp.Models;

namespace ShoppingListApp.Views;

public partial class RecipeFormPage : ContentPage
{
    private readonly ShoppingListController controller;
    private readonly ObservableCollection<Ingredient> draftIngredients = new();

    public RecipeFormPage(ShoppingListController controller)
    {
        InitializeComponent();
        this.controller = controller;

        var categories = new List<string>();

        foreach (Category category in controller.Model.Categories)
        {
            categories.Add(category.Name);
        }

        IngredientCategory.ItemsSource = categories;

        if (categories.Count > 0)
            IngredientCategory.SelectedIndex = 0;

        BindableLayout.SetItemsSource(DraftIngredients, draftIngredients);
    }

    private async void Cancel_Clicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private void RemoveDraftIngredient_Clicked(object? sender, EventArgs e)
    {
        var button = (Button)sender!;
        var ingredient = (Ingredient)button.BindingContext;
        draftIngredients.Remove(ingredient);
    }

    private async void AddDraftIngredient_Clicked(object sender, EventArgs e)
    {
        if (!decimal.TryParse(IngredientQuantity.Text, out decimal quantity))
        {
            await DisplayAlertAsync("Składnik", "Wpisz poprawną ilość składnika.", "OK");
            return;
        }

        try
        {
            Ingredient ingredient = Ingredient.CreateIngredient(
                IngredientName.Text ?? "",
                quantity,
                IngredientUnit.Text ?? "",
                IngredientCategory.SelectedItem as string ?? "");

            draftIngredients.Add(ingredient);
            IngredientName.Text = "";
            IngredientQuantity.Text = "1";
        }
        catch (FormatException ex)
        {
            await DisplayAlertAsync("Składnik", ex.Message, "OK");
        }
    }

    private async void AddRecipe_Clicked(object sender, EventArgs e)
    {
        try
        {
            controller.AddRecipe(
                RecipeName.Text ?? "",
                RecipeDescription.Text ?? "",
                draftIngredients.ToList());
            RecipeName.Text = "";
            RecipeDescription.Text = "";
            draftIngredients.Clear();
            await Navigation.PopAsync();
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidOperationException or FormatException)
        {
            await DisplayAlertAsync("Przepis", ex.Message, "OK");
        }
    }

}

