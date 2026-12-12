namespace CadDustLab;

public enum UiLanguage { Russian, English }

internal static class GameText
{
    internal static string Pick(this UiLanguage language, string russian, string english) =>
        language == UiLanguage.Russian ? russian : english;

    internal static string CreateHud(this UiLanguage language, string title, bool captured) =>
        language.Pick($"КОНТУР 26  /  {title}", $"CONTOUR 26  /  {title}") + (captured
            ? language.Pick("     F6 / Esc — пауза     B — закупка     Tab — счёт     H — настройки",
                "     F6 / Esc  PAUSE     B  BUY     Tab  SCORE     H  SETTINGS")
            : language.Pick("     F6 или C26GO — игра     C26MAP — карта     C26STOP — выход",
                "     F6 or C26GO  PLAY     C26MAP  MAP     C26STOP  EXIT"));

    internal static string BotName(this UiLanguage language, bool east, int id) =>
        $"{Side(language, east)} {id:00}";

    internal static string Side(this UiLanguage language, bool east) => east
        ? language.Pick("ВОСТОК", "EAST") : language.Pick("ЗАПАД", "WEST");
}

internal readonly record struct UiMessage(string Russian, string English)
{
    internal string In(UiLanguage language) => language.Pick(Russian, English);
    internal static readonly UiMessage Empty = new("", "");
}
