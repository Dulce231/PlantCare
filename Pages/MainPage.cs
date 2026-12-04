using PlantCare.Models;
using PlantCare.Services;

namespace PlantCare.Pages;

/// <summary>Inicio: acceso rápido a identificar, explorar y la colección.</summary>
public class MainPage : ContentPage
{
    private static readonly string[] Tips =
    {
        "Revisa la tierra con el dedo antes de regar: si los primeros 2 cm están secos, es momento de regar.",
        "Gira tus macetas cada semana para que la planta crezca derecha hacia la luz.",
        "Las hojas amarillas suelen indicar exceso de riego; las puntas secas, poca humedad.",
        "Limpia el polvo de las hojas con un paño húmedo para que respiren y reciban más luz.",
        "En invierno la mayoría de las plantas necesitan menos agua que en verano.",
        "Usa macetas con agujeros de drenaje para evitar que las raíces se pudran."
    };

    private readonly PlantStorageService _storage;
    private readonly HorizontalStackLayout _recent = new() { Spacing = 12 };
    private readonly Label _collectionCount = Ui.Muted("0 guardadas");

    public MainPage(PlantStorageService storage)
    {
        _storage = storage;
        Title = "Inicio";
        this.AsTabRoot();

        var greeting = new VerticalStackLayout
        {
            Spacing = 0,
            Children = { Ui.Muted(Greeting(), 15), Ui.Title("PlantCare", 30) }
        };

        Content = new ScrollView
        {
            Content = Ui.Stack(
                greeting,
                BuildHero(),
                BuildQuickActions(),
                Ui.Section("Mis plantas recientes"),
                new ScrollView { Orientation = ScrollOrientation.Horizontal,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = _recent },
                BuildTip())
        };

        Appearing += async (_, _) => await Ui.Run(LoadRecent);
    }

    private static string Greeting() => DateTime.Now.Hour switch
    {
        < 12 => "Buenos días",
        < 19 => "Buenas tardes",
        _ => "Buenas noches"
    };

    private static View BuildHero()
    {
        var title = new Label { Text = "¿Qué planta tienes enfrente?", FontSize = 22, FontFamily = Ui.Bold,
            TextColor = Colors.White };
        var text = new Label { Text = "Toma una foto y te decimos cuál es y cómo cuidarla.", FontSize = 15,
            TextColor = Color.FromArgb("#DDEFE3") };
        var button = new Button
        {
            Text = "Identificar ahora", ImageSource = ImageSource.FromFile("tab_camera.png"),
            BackgroundColor = Colors.White, TextColor = Ui.PrimaryDark,
            FontFamily = Ui.Bold, FontSize = 16, CornerRadius = 24, HeightRequest = 50,
            HorizontalOptions = LayoutOptions.Start, Padding = new Thickness(22, 0), Margin = new Thickness(0, 8, 0, 0)
        };
        button.Clicked += async (_, _) => await Shell.Current.GoToAsync("//identificar");

        var hero = Ui.Card(new VerticalStackLayout { Spacing = 6, Children = { title, text, button } }, 22);
        hero.Background = new LinearGradientBrush(new GradientStopCollection
        {
            new GradientStop(Ui.Primary, 0f),
            new GradientStop(Color.FromArgb("#4FA36E"), 1f)
        }, new Point(0, 0), new Point(1, 1));
        return hero;
    }

    private View BuildQuickActions()
    {
        var explore = QuickCard("tab_search.png", "Explorar", Ui.Muted("Miles de especies")).OnTap(
            () => Shell.Current.GoToAsync("//explorar"));
        var mine = QuickCard("tab_leaf.png", "Mi colección", _collectionCount).OnTap(
            () => Shell.Current.GoToAsync("//misplantas"));

        var grid = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }
        };
        grid.Add(explore, 0, 0);
        grid.Add(mine, 1, 0);
        return grid;
    }

    private static Border QuickCard(string iconSource, string title, Label subtitle) => Ui.Card(new VerticalStackLayout
    {
        Spacing = 8,
        Children = { Ui.Icon(iconSource, 28), Ui.Title(title, 17), subtitle }
    });

    private static View BuildTip()
    {
        var tip = Tips[Random.Shared.Next(Tips.Length)];
        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 6,
            Children = { Ui.Title("Consejo del día", 16), Ui.Body(tip) }
        }, 18, Ui.AccentSoft);
    }

    private async Task LoadRecent()
    {
        var plants = await _storage.GetPlantsAsync();
        _collectionCount.Text = plants.Count == 1 ? "1 guardada" : $"{plants.Count} guardadas";
        _recent.Children.Clear();

        if (plants.Count == 0)
        {
            _recent.Children.Add(Ui.Card(Ui.Muted("Aún no tienes plantas guardadas.\nIdentifica una para empezar tu colección.", 14),
                16).OnTap(() => Shell.Current.GoToAsync("//identificar")));
            return;
        }

        foreach (var plant in plants.Take(6))
            _recent.Children.Add(RecentCard(plant));
    }

    private static View RecentCard(Plant plant)
    {
        var name = new Label { Text = plant.CommonName, FontFamily = Ui.Bold, FontSize = 14, TextColor = Ui.Ink,
            LineBreakMode = LineBreakMode.TailTruncation, Margin = new Thickness(4, 0) };
        var card = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8, WidthRequest = 130,
            Children = { Ui.Photo(Ui.PlantImage(plant.PhotoPath), 110, 16), name }
        }, 8, radius: 20);
        return card.OnTap(() => Shell.Current.GoToAsync(nameof(ResultPage), new Dictionary<string, object>
        {
            ["plant"] = plant, ["saved"] = true
        }));
    }
}
