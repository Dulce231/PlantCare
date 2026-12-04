using Microsoft.Maui.Controls.Shapes;

namespace PlantCare.Pages;

/// <summary>Paleta, tipografía y componentes visuales reutilizables de PlantCare.</summary>
public static class Ui
{
    // Paleta
    public static readonly Color Primary = Color.FromArgb("#2E7D4F");
    public static readonly Color PrimaryDark = Color.FromArgb("#1E5B38");
    public static readonly Color PrimarySoft = Color.FromArgb("#E4F2E8");
    public static readonly Color Background = Color.FromArgb("#F5F8F3");
    public static readonly Color Surface = Colors.White;
    public static readonly Color Ink = Color.FromArgb("#1C2B22");
    public static readonly Color InkMuted = Color.FromArgb("#66766C");
    public static readonly Color Line = Color.FromArgb("#E2E9E3");
    public static readonly Color AccentSoft = Color.FromArgb("#FFF4DC");
    public static readonly Color Danger = Color.FromArgb("#C6533F");

    public const string Regular = "OpenSansRegular";
    public const string Bold = "OpenSansSemibold";

    // Texto
    public static Label Title(string text, double size = 26) => new()
    {
        Text = text, FontSize = size, FontFamily = Bold, TextColor = Ink, LineBreakMode = LineBreakMode.WordWrap
    };

    public static Label Body(string text, double size = 15) => new()
    {
        Text = text, FontSize = size, FontFamily = Regular, TextColor = Ink, LineHeight = 1.2
    };

    public static Label Muted(string text, double size = 13) => new()
    {
        Text = text, FontSize = size, FontFamily = Regular, TextColor = InkMuted
    };

    public static Label Section(string text) => new()
    {
        Text = text, FontSize = 18, FontFamily = Bold, TextColor = Ink, Margin = new Thickness(0, 8, 0, 0)
    };

    public static Image Icon(string source, double size = 24) => new()
    {
        Source = source, WidthRequest = size, HeightRequest = size, Aspect = Aspect.AspectFit,
        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center
    };

    // Contenedores
    public static Shadow SoftShadow() => new()
    {
        Brush = new SolidColorBrush(Colors.Black), Opacity = 0.08f, Radius = 14, Offset = new Point(0, 4)
    };

    public static Border Card(View content, double padding = 16, Color? background = null, double radius = 20) => new()
    {
        Content = content,
        Padding = padding,
        BackgroundColor = background ?? Surface,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = radius },
        Shadow = SoftShadow()
    };

    public static VerticalStackLayout Stack(params View[] children)
    {
        var stack = new VerticalStackLayout { Padding = new Thickness(20, 16, 20, 28), Spacing = 14 };
        foreach (var child in children) stack.Children.Add(child);
        return stack;
    }

    public static Border Chip(string text, Color? background = null, Color? textColor = null) => new()
    {
        Padding = new Thickness(12, 6),
        BackgroundColor = background ?? PrimarySoft,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = 14 },
        HorizontalOptions = LayoutOptions.Start,
        Content = new Label { Text = text, FontSize = 13, FontFamily = Bold, TextColor = textColor ?? PrimaryDark }
    };

    /// <summary>Fila con ícono redondo, título y texto (usada para cuidados y datos).</summary>
    public static Border InfoRow(string iconSource, string title, string value)
    {
        var icon = new Border
        {
            WidthRequest = 44, HeightRequest = 44, BackgroundColor = PrimarySoft, StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            Content = Icon(iconSource, 22)
        };
        var texts = new VerticalStackLayout
        {
            Spacing = 2, VerticalOptions = LayoutOptions.Center,
            Children = { Muted(title), Body(value) }
        };
        var grid = new Grid
        {
            ColumnSpacing = 14,
            ColumnDefinitions = { new ColumnDefinition(44), new ColumnDefinition(GridLength.Star) }
        };
        grid.Add(icon, 0, 0);
        grid.Add(texts, 1, 0);
        return Card(grid, 14);
    }

    /// <summary>Hace tocable cualquier vista.</summary>
    public static T OnTap<T>(this T view, Func<Task> action) where T : View
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await Run(action);
        view.GestureRecognizers.Add(tap);
        return view;
    }

    // Botones
    public static Button PrimaryButton(string text, Func<Task> action, string? icon = null) =>
        MakeButton(text, action, Primary, Colors.White, null, icon);

    public static Button SecondaryButton(string text, Func<Task> action, string? icon = null) =>
        MakeButton(text, action, Surface, PrimaryDark, Primary, icon);

    public static Button DangerButton(string text, Func<Task> action, string? icon = null) =>
        MakeButton(text, action, Surface, Danger, Danger, icon);

    private static Button MakeButton(string text, Func<Task> action, Color background, Color textColor, Color? border, string? icon)
    {
        var button = new Button
        {
            Text = text, ImageSource = icon is null ? null : ImageSource.FromFile(icon),
            BackgroundColor = background, TextColor = textColor, FontFamily = Bold, FontSize = 16,
            CornerRadius = 26, HeightRequest = 54, Padding = new Thickness(20, 0),
            BorderColor = border ?? Colors.Transparent, BorderWidth = border is null ? 0 : 1.5
        };
        button.Clicked += async (_, _) =>
        {
            button.IsEnabled = false;
            try { await Run(action); }
            finally { button.IsEnabled = true; }
        };
        return button;
    }

    /// <summary>Ejecuta una acción mostrando el error en lugar de cerrar la app.</summary>
    public static async Task Run(Func<Task> action)
    {
        try { await action(); }
        catch (Exception ex)
        {
            if (Shell.Current is not null)
                await Shell.Current.DisplayAlertAsync("Algo salió mal", ex.Message, "Aceptar");
        }
    }

    /// <summary>Descripción sencilla con botón "Ver más" para leer el texto completo.</summary>
    public static Border DescriptionCard(string simple, string full)
    {
        var text = Body(simple);
        var stack = new VerticalStackLayout { Spacing = 10, Children = { text } };
        if (!string.IsNullOrWhiteSpace(full) && full != simple)
        {
            var toggle = new Label { Text = "Ver más detalles ▾", FontFamily = Bold, FontSize = 14, TextColor = Primary };
            var expanded = false;
            toggle.OnTap(() =>
            {
                expanded = !expanded;
                text.Text = expanded ? full : simple;
                toggle.Text = expanded ? "Ver menos ▴" : "Ver más detalles ▾";
                return Task.CompletedTask;
            });
            stack.Children.Add(toggle);
        }
        return Card(stack);
    }

    // Estados
    public static View Loading(string message) => new VerticalStackLayout
    {
        Spacing = 14, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center,
        Children =
        {
            new ActivityIndicator { IsRunning = true, Color = Primary, WidthRequest = 48, HeightRequest = 48 },
            new Label { Text = message, FontSize = 15, TextColor = InkMuted, HorizontalTextAlignment = TextAlignment.Center }
        }
    };

    public static View EmptyState(string iconSource, string title, string message, Button? action = null)
    {
        var stack = new VerticalStackLayout
        {
            Spacing = 10, Padding = 28, VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Border
                {
                    WidthRequest = 64, HeightRequest = 64, BackgroundColor = PrimarySoft, StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 32 }, HorizontalOptions = LayoutOptions.Center,
                    Content = Icon(iconSource, 30)
                },
                new Label { Text = title, FontSize = 20, FontFamily = Bold, TextColor = Ink,
                    HorizontalTextAlignment = TextAlignment.Center },
                new Label { Text = message, FontSize = 15, TextColor = InkMuted,
                    HorizontalTextAlignment = TextAlignment.Center }
            }
        };
        if (action is not null)
        {
            action.Margin = new Thickness(0, 10, 0, 0);
            stack.Children.Add(action);
        }
        return stack;
    }

    public static View ErrorState(string message, Func<Task> retry) =>
        EmptyState("icon_info.png", "No pudimos cargar la información", message,
            PrimaryButton("Reintentar", retry, "icon_refresh.png"));

    /// <summary>Imagen desde un archivo local o desde una URL (plantas guardadas desde Explorar).</summary>
    public static ImageSource? PlantImage(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            return ImageSource.FromUri(new Uri(path));
        return File.Exists(path) ? ImageSource.FromFile(path) : null;
    }

    /// <summary>Foto con esquinas redondeadas y fondo verde suave mientras carga.</summary>
    public static Border Photo(ImageSource? source, double height, double radius = 24) => new()
    {
        HeightRequest = height,
        BackgroundColor = PrimarySoft,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = radius },
        Content = source is null
            ? Icon("tab_leaf.png", 48)
            : new Image { Source = source, Aspect = Aspect.AspectFill }
    };

    /// <summary>Página raíz de pestaña: sin barra de título (cada pantalla dibuja su encabezado).</summary>
    public static void AsTabRoot(this ContentPage page)
    {
        page.BackgroundColor = Background;
        Shell.SetNavBarIsVisible(page, false);
    }
}
