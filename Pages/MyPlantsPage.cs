using System.Collections.ObjectModel;
using PlantCare.Models;
using PlantCare.Services;

namespace PlantCare.Pages;

/// <summary>Colección del usuario en una cuadrícula de tarjetas.</summary>
public class MyPlantsPage : ContentPage
{
    private readonly PlantStorageService _storage;
    private readonly ObservableCollection<Plant> _plants = new();
    private readonly CollectionView _grid;
    private readonly View _empty;
    private readonly Label _count = Ui.Muted("", 15);
    private readonly Button _deleteAll;

    public MyPlantsPage(PlantStorageService storage)
    {
        _storage = storage;
        Title = "Mis plantas";
        this.AsTabRoot();
        _deleteAll = Ui.DangerButton("Eliminar todas", DeleteAllAsync, "icon_trash.png");

        _grid = new CollectionView
        {
            ItemsSource = _plants,
            SelectionMode = SelectionMode.Single,
            ItemsLayout = new GridItemsLayout(2, ItemsLayoutOrientation.Vertical)
            {
                HorizontalItemSpacing = 12, VerticalItemSpacing = 12
            },
            ItemTemplate = new DataTemplate(BuildCard),
            Footer = new BoxView { HeightRequest = 20, Color = Colors.Transparent }
        };
        _grid.SelectionChanged += async (_, e) =>
        {
            if (e.CurrentSelection.FirstOrDefault() is not Plant plant) return;
            _grid.SelectedItem = null;
            await Shell.Current.GoToAsync(nameof(ResultPage), new Dictionary<string, object>
            {
                ["plant"] = plant, ["saved"] = true
            });
        };

        _empty = Ui.EmptyState("tab_leaf.png", "Tu colección está vacía",
            "Identifica una planta o búscala en Explorar y guárdala aquí.",
            Ui.PrimaryButton("Identificar mi primera planta", () => Shell.Current.GoToAsync("//identificar"), "tab_camera.png"));

        var header = new VerticalStackLayout
        {
            Spacing = 8,
            Children = { Ui.Title("Mis plantas"), _count, _deleteAll }
        };
        var root = new Grid
        {
            Padding = new Thickness(20, 16, 20, 0),
            RowSpacing = 14,
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) }
        };
        root.Add(header, 0, 0);
        root.Add(_grid, 0, 1);
        root.Add(_empty, 0, 1);
        Content = root;

        Appearing += async (_, _) => await Ui.Run(Load);
    }

    private async Task Load()
    {
        var plants = await _storage.GetPlantsAsync();
        _plants.Clear();
        foreach (var plant in plants) _plants.Add(plant);

        _count.Text = plants.Count switch
        {
            0 => "Aún no has guardado plantas",
            1 => "1 planta en tu colección",
            _ => $"{plants.Count} plantas en tu colección"
        };
        _empty.IsVisible = plants.Count == 0;
        _grid.IsVisible = plants.Count > 0;
        _deleteAll.IsVisible = plants.Count > 0;
    }

    private async Task DeleteAllAsync()
    {
        var plants = await _storage.GetPlantsAsync();
        if (plants.Count == 0) return;

        var confirm = await DisplayAlertAsync("Eliminar todas las plantas",
            $"¿Quieres eliminar las {plants.Count} plantas guardadas? Esta acción no se puede deshacer.",
            "Eliminar todas", "Cancelar");
        if (!confirm) return;

        await _storage.DeleteAllPlantsAsync();
        await Load();
    }

    private static View BuildCard()
    {
        var image = new Image { Aspect = Aspect.AspectFill };
        image.SetBinding(Image.SourceProperty, new Binding(nameof(Plant.PhotoPath),
            converter: new FuncConverter<string, ImageSource?>(Ui.PlantImage)));

        var photo = new Border
        {
            HeightRequest = 130, BackgroundColor = Ui.PrimarySoft, StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
            Content = image
        };

        var name = new Label { FontFamily = Ui.Bold, FontSize = 15, TextColor = Ui.Ink,
            LineBreakMode = LineBreakMode.TailTruncation };
        name.SetBinding(Label.TextProperty, nameof(Plant.CommonName));

        var scientific = new Label { FontSize = 12, FontAttributes = FontAttributes.Italic, TextColor = Ui.InkMuted,
            LineBreakMode = LineBreakMode.TailTruncation };
        scientific.SetBinding(Label.TextProperty, nameof(Plant.ScientificName));

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 4,
            Children = { photo, new VerticalStackLayout { Padding = new Thickness(4, 6, 4, 2), Children = { name, scientific } } }
        }, 8);
    }
}

/// <summary>Convertidor sencillo basado en una función.</summary>
public class FuncConverter<TIn, TOut>(Func<TIn?, TOut> convert) : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
        convert(value is TIn v ? v : default);

    public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
        throw new NotSupportedException();
}
