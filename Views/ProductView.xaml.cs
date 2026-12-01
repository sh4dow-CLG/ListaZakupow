using System.Globalization;
using ShoppingListApp.Controllers;
using ShoppingListApp.Models;

namespace ShoppingListApp.Views;

public partial class ProductView : ContentView
{
    private readonly Product product;
    private readonly Category category;
    private readonly ShoppingListController controller;
    public event EventHandler? Changed;

    public ProductView(Category category, Product product, ShoppingListController controller)
    {
        InitializeComponent();
        this.category = category;
        this.product = product;
        this.controller = controller;
        BindingContext = product;
        QuantityEntry.Text = product.Quantity.ToString(CultureInfo.CurrentCulture);
        PurchasedCheckBox.IsChecked = product.Purchased;
        DetailsLabel.Text = $"{product.Unit} · {category.Name}";
        if (!string.IsNullOrWhiteSpace(product.Store))
            DetailsLabel.Text += $" · {product.Store}";
        if (product.Purchased)
        {
            NameLabel.TextDecorations = TextDecorations.Strikethrough;
            DetailsLabel.Text += " · Kupiony";
        }

        SemanticProperties.SetDescription(PurchasedCheckBox, $"Kupiono produkt {product.Name}");
        SemanticProperties.SetDescription(QuantityEntry, $"Ilość produktu {product.Name}, w jednostce {product.Unit}");
        SemanticProperties.SetDescription(DecreaseButton, $"Zmniejsz ilość produktu {product.Name} o jeden");
        SemanticProperties.SetDescription(IncreaseButton, $"Zwiększ ilość produktu {product.Name} o jeden");
        SemanticProperties.SetDescription(DeleteButton, $"Usuń produkt {product.Name}");
    }

    private async Task SaveQuantityAsync(decimal quantity)
    {
        try
        {
            controller.ChangeQuantity(product, quantity);
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidOperationException or FormatException)
        {
            QuantityEntry.Text = product.Quantity.ToString(CultureInfo.CurrentCulture);
            await ShowMessage("Ilość", ex.Message);
        }
    }

    private async Task ReadQuantityAsync()
    {
        if (!decimal.TryParse(QuantityEntry.Text, out decimal quantity) || quantity <= 0)
        {
            QuantityEntry.Text = product.Quantity.ToString(CultureInfo.CurrentCulture);
            await ShowMessage("Ilość", "Wpisz ilość większą od zera.");
            return;
        }

        if (quantity != product.Quantity)
            await SaveQuantityAsync(quantity);
    }

    private async void Quantity_Unfocused(object sender, FocusEventArgs e) => await ReadQuantityAsync();
    private async void Quantity_Completed(object sender, EventArgs e) => await ReadQuantityAsync();

    private async void Decrease_Clicked(object sender, EventArgs e)
    {
        if (product.Quantity <= 1)
        {
            await ShowMessage("Ilość", "Po odjęciu jednego ilość byłaby równa zero lub ujemna.");
            return;
        }

        await SaveQuantityAsync(product.Quantity - 1);
    }

    private async void Increase_Clicked(object sender, EventArgs e)
    {
        if (product.Quantity == decimal.MaxValue)
        {
            await ShowMessage("Ilość", "Osiągnięto maksymalną ilość.");
            return;
        }

        await SaveQuantityAsync(product.Quantity + 1);
    }

    private async void Purchased_Changed(object sender, CheckedChangedEventArgs e)
    {
        if (controller == null || product.Purchased == e.Value)
            return;

        try
        {
            controller.ChangePurchased(product, e.Value);
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            PurchasedCheckBox.IsChecked = product.Purchased;
            await ShowMessage("Stan zakupu", ex.Message);
        }
    }

    private async void Delete_Clicked(object sender, EventArgs e)
    {
        bool confirmed = await Application.Current!.Windows[0].Page!.DisplayAlertAsync(
            "Usuwanie produktu",
            $"Usunąć produkt „{product.Name}”?",
            "Usuń",
            "Anuluj");

        if (!confirmed)
            return;

        try
        {
            controller.DeleteProduct(category, product);
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await ShowMessage("Usuwanie produktu", ex.Message);
        }
    }

    private static Task ShowMessage(string title, string message) =>
        Application.Current!.Windows[0].Page!.DisplayAlertAsync(title, message, "OK");
}
