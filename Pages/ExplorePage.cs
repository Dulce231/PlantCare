using System.Collections.ObjectModel;
using PlantCare.Models;
using PlantCare.Services;

namespace PlantCare.Pages;

/// <summary>
/// Explorador de plantas (API pública de iNaturalist, sin llave): lista con foto,
/// indicador de carga, error con "Reintentar", buscador, búsquedas rápidas y paginación infinita.
/// </summary>
public class ExplorePage : ContentPage
{
    private static readonly (string Label, string Query)[] QuickSearches =
    {
        ("✨ Populares", ""), ("🌹 Rosas", "Rosa"), ("🌵 Cactus", "Cactus"), ("🌸 Orquídeas", "Orchid"),
        ("🌿 Helechos", "Fern"), ("🌻 Girasoles", "Helianthus"), ("🌳 Robles", "Quercus"), ("🍅 Tomate", "Solanum")
    };

    private readonly INaturalistService _api;
    private readonly ObservableCollection<Taxon> _items = new();
    private readonly CollectionView _list;
    private readonly Grid _body = new();
    private readonly SearchBar _search;
    private readonly Label _status = Ui.Muted("");
    private readonly ActivityIndicator _footer = new()
    {
        IsRunning = true, Color = Ui.Primary, HeightRequest = 36, Margin = 12, IsVisible = false
    };
    private readonly HorizontalStackLayout _chips = new() { Spacing = 8 };

    private CancellationTokenSource? _cts;
    private bool _isLoading, _hasMore = true, _loadedOnce, _updatingSearchText;
    private int _page;
    private string? _query;

    public ExplorePage(INaturalistService api)
    {
        _api = api;
        Title = "Explorar";
        this.AsTabRoot();

        _search = new SearchBar
        {
            Placeholder = "Buscar por nombre…",
            TextColor = Ui.Ink, PlaceholderColor = Ui.InkMuted, CancelButtonColor = Ui.Ink,
            BackgroundColor = Colors.Transparent, FontFamily = Ui.Regular
        };
        _search.SearchButtonPressed += async (_, _) => await StartSearch(_search.Text);
        _search.TextChanged += async (_, e) =>
        {
            if (!_updatingSearchText && string.IsNullOrWhiteSpace(e.NewTextValue) && _query is not null)
                await StartSearch(null);
        };
        var searchCard = Ui.Card(_search, 0, radius: 26);
        searchCard.Padding = new Thickness(4, 0);

        foreach (var (label, query) in QuickSearches)
            _chips.Children.Add(Ui.Chip(label, Ui.Surface, Ui.Ink).OnTap(async () =>
            {
                _updatingSearchText = true;
                _search.Text = query;
                _updatingSearchText = false;
                await StartSearch(query);
            }));

        _list = new CollectionView
        {
            ItemsSource = _items,
            SelectionMode = SelectionMode.Single,
            RemainingItemsThreshold = 6,
            ItemTemplate = new DataTemplate(BuildRow),
            Footer = _footer
        };
        _list.RemainingItemsThresholdReached += async (_, _) => await LoadNextPage();
        _list.SelectionChanged += async (_, e) =>
        {
            if (e.CurrentSelection.FirstOrDefault() is not Taxon taxon) return;
            _list.SelectedItem = null;
            await Shell.Current.GoToAsync(nameof(TaxonDetailPage), new Dictionary<string, object> { ["taxon"] = taxon });
        };

        var header = new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                new VerticalStackLayout { Spacing = 2, Children = { Ui.Title("Explorar"), Ui.Muted("Descubre especies de todo el mundo", 15) } },
                searchCard,
                new ScrollView { Orientation = ScrollOrientation.Horizontal,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = _chips },
                _status
            }
        };

        var root = new Grid
        {
            Padding = new Thickness(20, 16, 20, 0),
            RowSpacing = 8,
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) }
        };
        root.Add(header, 0, 0);
        root.Add(_body, 0, 1);
        Content = root;

        Appearing += async (_, _) =>
        {
            if (!_loadedOnce && !_isLoading) await Reload();
        };
    }

    private static View BuildRow()
    {
        var image = new Image { Aspect = Aspect.AspectFill };
        image.SetBinding(Image.SourceProperty, nameof(Taxon.ThumbnailUrl));
        var photo = new Border
        {
            WidthRequest = 72, HeightRequest = 72, BackgroundColor = Ui.PrimarySoft, StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 }, Content = image
        };

        var name = new Label { FontSize = 16, FontFamily = Ui.Bold, TextColor = Ui.Ink, LineBreakMode = LineBreakMode.TailTruncation };
        name.SetBinding(Label.TextProperty, nameof(Taxon.DisplayName));
        var scientific = new Label { FontSize = 13, FontAttributes = FontAttributes.Italic, TextColor = Ui.InkMuted,
            LineBreakMode = LineBreakMode.TailTruncation };
        scientific.SetBinding(Label.TextProperty, nameof(Taxon.Name));
        var observations = new Label { FontSize = 12, TextColor = Ui.Primary, FontFamily = Ui.Bold };
        observations.SetBinding(Label.TextProperty, nameof(Taxon.ObservationsText));

        var grid = new Grid
        {
            ColumnSpacing = 14,
            ColumnDefinitions = { new ColumnDefinition(72), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        grid.Add(photo, 0, 0);
        grid.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center,
            Children = { name, scientific, observations } }, 1, 0);
        grid.Add(new Label { Text = "›", FontSize = 26, TextColor = Ui.InkMuted, VerticalOptions = LayoutOptions.Center }, 2, 0);

        var card = Ui.Card(grid, 10);
        card.Margin = new Thickness(0, 6);
        return card;
    }

    private async Task StartSearch(string? text)
    {
        _query = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        await Reload();
    }

    private async Task Reload()
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        _isLoading = false;
        _footer.IsVisible = false;
        _status.Text = "";
        _items.Clear();
        _page = 0;
        _hasMore = true;
        await LoadNextPage();
    }

    private async Task LoadNextPage()
    {
        if (_isLoading || !_hasMore) return;
        _isLoading = true;
        var token = _cts?.Token ?? CancellationToken.None;
        var firstPage = _items.Count == 0;

        if (firstPage) Show(Ui.Loading("Cargando plantas..."));
        else _footer.IsVisible = true;

        try
        {
            var response = await _api.GetPlantsAsync(_page + 1, _query, token);
            if (token.IsCancellationRequested) return;

            _page++;
            foreach (var taxon in response.Results) _items.Add(taxon);
            _hasMore = response.Results.Count > 0 && _items.Count < response.TotalResults;
            _loadedOnce = true;

            _status.Text = _query is null
                ? $"Especies más observadas · {response.TotalResults:N0} en total"
                : $"{response.TotalResults:N0} resultados para “{_query}”";

            Show(_items.Count == 0
                ? Ui.EmptyState("🔍", "Sin resultados", "No encontramos plantas con ese nombre. Prueba con otra palabra.")
                : _list);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (token.IsCancellationRequested) return;

            if (_items.Count == 0)
            {
                _status.Text = "";
                Show(Ui.ErrorState(ErrorMessages.Friendly(ex), Reload));
            }
            else
            {
                _footer.IsVisible = false;
                _hasMore = false;
                var retry = await DisplayAlertAsync("No se pudieron cargar más plantas", ErrorMessages.Friendly(ex), "Reintentar", "Cancelar");
                if (!token.IsCancellationRequested)
                {
                    _hasMore = true;
                    if (retry)
                    {
                        _isLoading = false;
                        await LoadNextPage();
                    }
                }
            }
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                _footer.IsVisible = false;
                _isLoading = false;
            }
        }
    }

    private void Show(View view)
    {
        if (_body.Children.Count == 1 && _body.Children[0] == view) return;
        _body.Children.Clear();
        _body.Children.Add(view);
    }
}
