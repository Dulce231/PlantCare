using System.Collections.ObjectModel;
using PlantCare.Models;
using PlantCare.Services;

namespace PlantCare.Pages;

/// <summary>
/// "Explorador de plantas": lista de especies traídas de iNaturalist con
/// indicador de carga, mensaje de error con "Reintentar", buscador y paginación infinita.
/// </summary>
public class ExplorePage : ContentPage
{
    private readonly INaturalistService _api;
    private readonly ObservableCollection<Taxon> _items = new();

    private readonly CollectionView _list;
    private readonly ActivityIndicator _loading;
    private readonly VerticalStackLayout _loadingView;
    private readonly VerticalStackLayout _errorView;
    private readonly Label _errorText;
    private readonly Label _emptyText;
    private readonly Label _status;
    private readonly SearchBar _search;

    private CancellationTokenSource? _cts;
    private bool _isLoading;
    private bool _hasMore = true;
    private int _page;
    private string? _query;
    private bool _loadedOnce;

    public ExplorePage(INaturalistService api)
    {
        _api = api;
        Title = "Explorar";
        BackgroundColor = PageHelpers.Cream;

        _search = new SearchBar
        {
            Placeholder = "Buscar planta (ej. rosa, cactus, helecho)",
            TextColor = Colors.Black,
            PlaceholderColor = Colors.Gray,
            CancelButtonColor = Colors.Black,
            BackgroundColor = Colors.White
        };
        _search.SearchButtonPressed += async (_, _) => await StartSearch(_search.Text);
        _search.TextChanged += async (_, e) =>
        {
            // Al borrar el texto, vuelve a la lista completa.
            if (string.IsNullOrWhiteSpace(e.NewTextValue) && !string.IsNullOrWhiteSpace(_query))
                await StartSearch(null);
        };

        _status = new Label { FontSize = 13, TextColor = Colors.DimGray, Margin = new Thickness(4, 0) };

        _list = new CollectionView
        {
            ItemsSource = _items,
            SelectionMode = SelectionMode.Single,
            RemainingItemsThreshold = 5,
            ItemTemplate = new DataTemplate(BuildRow),
            Footer = new ActivityIndicator { IsRunning = true, Color = PageHelpers.Green,
                HeightRequest = 40, Margin = 10, IsVisible = false }
        };
        _list.RemainingItemsThresholdReached += async (_, _) => await LoadNextPage();
        _list.SelectionChanged += async (_, e) =>
        {
            if (e.CurrentSelection.FirstOrDefault() is not Taxon taxon) return;
            _list.SelectedItem = null;
            await Shell.Current.GoToAsync(nameof(TaxonDetailPage),
                new Dictionary<string, object> { ["taxon"] = taxon });
        };

        _loading = new ActivityIndicator { IsRunning = true, Color = PageHelpers.Green,
            WidthRequest = 50, HeightRequest = 50 };
        _loadingView = new VerticalStackLayout
        {
            Spacing = 12, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center,
            Children = { _loading, PageHelpers.Body("Cargando plantas...") }
        };

        _errorText = new Label { FontSize = 16, TextColor = Colors.Black,
            HorizontalTextAlignment = TextAlignment.Center };
        var retry = PageHelpers.GreenButton("🔄 Reintentar", async () => await Reload());
        _errorView = new VerticalStackLayout
        {
            Spacing = 16, Padding = 24, IsVisible = false,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = "📡", FontSize = 48, HorizontalOptions = LayoutOptions.Center },
                new Label { Text = "No pudimos cargar las plantas", FontSize = 20,
                    FontAttributes = FontAttributes.Bold, HorizontalTextAlignment = TextAlignment.Center },
                _errorText,
                retry
            }
        };

        _emptyText = new Label { Text = "No se encontraron plantas con ese nombre.", IsVisible = false,
            FontSize = 16, TextColor = Colors.Black, HorizontalTextAlignment = TextAlignment.Center,
            VerticalOptions = LayoutOptions.Center, Margin = 24 };

        var body = new Grid();
        body.Add(_list);
        body.Add(_loadingView);
        body.Add(_errorView);
        body.Add(_emptyText);

        var root = new Grid
        {
            Padding = new Thickness(12, 8),
            RowSpacing = 6,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };
        root.Add(_search, 0, 0);
        root.Add(_status, 0, 1);
        root.Add(body, 0, 2);
        Content = root;

        Appearing += async (_, _) =>
        {
            if (!_loadedOnce) await Reload();
        };
    }

    private static View BuildRow()
    {
        var image = new Image { WidthRequest = 64, HeightRequest = 64, Aspect = Aspect.AspectFill };
        image.SetBinding(Image.SourceProperty, nameof(Taxon.ThumbnailUrl));

        var name = new Label { FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = Colors.Black,
            LineBreakMode = LineBreakMode.TailTruncation };
        name.SetBinding(Label.TextProperty, nameof(Taxon.DisplayName));

        var scientific = new Label { FontSize = 14, FontAttributes = FontAttributes.Italic,
            TextColor = PageHelpers.DarkGreen, LineBreakMode = LineBreakMode.TailTruncation };
        scientific.SetBinding(Label.TextProperty, nameof(Taxon.Name));

        var observations = new Label { FontSize = 12, TextColor = Colors.DimGray };
        observations.SetBinding(Label.TextProperty, nameof(Taxon.ObservationsText));

        var texts = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center,
            Children = { name, scientific, observations } };

        var grid = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(64), new ColumnDefinition(GridLength.Star) }
        };
        grid.Add(new Border
        {
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
            BackgroundColor = Color.FromArgb("#E3EBDD"),
            Content = image
        }, 0, 0);
        grid.Add(texts, 1, 0);

        return new Border
        {
            Margin = new Thickness(0, 4),
            Padding = 10,
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#E3EBDD"),
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
            Content = grid
        };
    }

    private async Task StartSearch(string? text)
    {
        _query = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        await Reload();
    }

    /// <summary>Reinicia la lista y carga la primera página.</summary>
    private async Task Reload()
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        _isLoading = false;
        _items.Clear();
        _page = 0;
        _hasMore = true;
        await LoadNextPage(isFirstPage: true);
    }

    private async Task LoadNextPage(bool isFirstPage = false)
    {
        if (_isLoading || !_hasMore) return;
        _isLoading = true;
        var token = _cts?.Token ?? CancellationToken.None;

        ShowState(loading: isFirstPage);
        if (_list.Footer is View footer) footer.IsVisible = !isFirstPage;

        try
        {
            var response = await _api.GetPlantsAsync(_page + 1, _query, token);
            if (token.IsCancellationRequested) return;

            _page++;
            foreach (var taxon in response.Results)
                _items.Add(taxon);

            _hasMore = response.Results.Count > 0 && _items.Count < response.TotalResults;
            _loadedOnce = true;
            _status.Text = _query is null
                ? $"Mostrando {_items.Count:N0} de {response.TotalResults:N0} especies"
                : $"{response.TotalResults:N0} resultados para \"{_query}\"";
            ShowState(empty: _items.Count == 0);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Se canceló porque empezó una nueva búsqueda: no es un error.
        }
        catch (Exception ex)
        {
            if (_items.Count == 0)
            {
                _errorText.Text = ErrorMessages.Friendly(ex);
                ShowState(error: true);
            }
            else
            {
                // Ya hay datos en pantalla: se avisa sin perder la lista.
                ShowState();
                var retry = await DisplayAlertAsync("Sin conexión", ErrorMessages.Friendly(ex), "Reintentar", "Cancelar");
                _isLoading = false;
                if (retry) await LoadNextPage();
                return;
            }
        }
        finally
        {
            if (_list.Footer is View f) f.IsVisible = false;
            if (!token.IsCancellationRequested) _isLoading = false;
        }
    }

    private void ShowState(bool loading = false, bool error = false, bool empty = false)
    {
        _loadingView.IsVisible = loading;
        _loading.IsRunning = loading;
        _errorView.IsVisible = error;
        _emptyText.IsVisible = empty;
        _list.IsVisible = !loading && !error && !empty;
        _status.IsVisible = !loading && !error;
    }
}
