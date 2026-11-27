using Microsoft.Maui.Controls;

namespace PlantCare.Pages;

public static class PageHelpers
{
    public static readonly Color Green = Color.FromArgb("#6FAF50");
    public static readonly Color DarkGreen = Color.FromArgb("#294B2B");
    public static readonly Color Cream = Color.FromArgb("#F7F6EF");

    public static Label Heading(string text, double size = 26) =>
        new() { Text = text, FontSize = size, FontAttributes = FontAttributes.Bold,
                TextColor = Colors.Black, HorizontalOptions = LayoutOptions.Center };

    public static Button GreenButton(string text, Action action)
    {
        var button = new Button
        {
            Text = text, BackgroundColor = Green, TextColor = Colors.Black,
            CornerRadius = 24, FontAttributes = FontAttributes.Bold,
            Padding = new Thickness(18, 12)
        };
        button.Clicked += (_, _) => action();
        return button;
    }

    public static VerticalStackLayout Layout(params View[] children)
    {
        var stack = new VerticalStackLayout
        {
            Padding = 20, Spacing = 16, BackgroundColor = Cream
        };
        foreach (var child in children) stack.Children.Add(child);
        return stack;
    }

    /// <summary>Imagen desde un archivo local o desde una URL (plantas guardadas desde Explorar).</summary>
    public static ImageSource? PlantImage(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        return path.StartsWith("http", StringComparison.OrdinalIgnoreCase)
            ? ImageSource.FromUri(new Uri(path))
            : File.Exists(path) ? ImageSource.FromFile(path) : null;
    }

    public static Label Body(string text) =>
        new() { Text = text, FontSize = 16, TextColor = Colors.Black };
}