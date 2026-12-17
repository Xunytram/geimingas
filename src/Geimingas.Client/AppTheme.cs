using MudBlazor;

namespace Geimingas.Client;

/// <summary>
/// The site's colour palette and fonts. One dark palette: navy backgrounds, violet as the main
/// accent, cyan as the second accent, amber for scores. The same colours are repeated as CSS
/// variables in wwwroot/css/app.css for the hand-written styles.
/// </summary>
public static class AppTheme
{
    private static readonly string[] HeadingFont = ["Exo 2", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] BodyFont = ["Segoe UI", "system-ui", "-apple-system", "Roboto", "sans-serif"];

    public static readonly MudTheme Theme = new()
    {
        PaletteDark = new PaletteDark
        {
            Primary = "#8b5cf6",
            PrimaryContrastText = "#ffffff",
            Secondary = "#22d3ee",
            SecondaryContrastText = "#0b0e1a",
            Tertiary = "#f59e0b",
            Background = "#0b0e1a",
            Surface = "#151a2e",
            AppbarBackground = "#0f1326",
            AppbarText = "#e5e7f0",
            DrawerBackground = "#0f1326",
            DrawerText = "#e5e7f0",
            DrawerIcon = "#a78bfa",
            TextPrimary = "#e5e7f0",
            TextSecondary = "#9ca3bf",
            ActionDefault = "#c4c8dc",
            LinesDefault = "#2a3050",
            LinesInputs = "#3a4168",
            Divider = "#2a3050",
            Success = "#34d399",
            Warning = "#f59e0b",
            Error = "#f87171",
            Info = "#60a5fa",
        },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = BodyFont },
            H1 = new H1Typography { FontFamily = HeadingFont, FontWeight = "800" },
            H2 = new H2Typography { FontFamily = HeadingFont, FontWeight = "800" },
            H3 = new H3Typography { FontFamily = HeadingFont, FontWeight = "700" },
            H4 = new H4Typography { FontFamily = HeadingFont, FontWeight = "700" },
            H5 = new H5Typography { FontFamily = HeadingFont, FontWeight = "600" },
            H6 = new H6Typography { FontFamily = HeadingFont, FontWeight = "600" },
            Button = new ButtonTypography { FontFamily = HeadingFont, FontWeight = "600", TextTransform = "none" },
            Overline = new OverlineTypography { FontFamily = HeadingFont, FontWeight = "600", LetterSpacing = ".12em" },
        },
        LayoutProperties = new LayoutProperties { DefaultBorderRadius = "10px" },
    };
}
