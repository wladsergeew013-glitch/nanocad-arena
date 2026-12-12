namespace CadDustLab;

public enum UiLanguage { Russian, English }

internal static class GameText
{
    internal static string Pick(this UiLanguage language, string russian, string english) =>
        language == UiLanguage.Russian ? russian : english;

    internal static string BotName(this UiLanguage language, bool east, int id) =>
        $"{Side(language, east)} {id:00}";

    internal static string Side(this UiLanguage language, bool east) => east
        ? language.Pick("МАШИНЫ", "MACHINES") : language.Pick("ЛЮДИ", "HUMANS");
}

internal readonly record struct UiMessage(string Russian, string English)
{
    internal string In(UiLanguage language) => language.Pick(Russian, English);
    internal static readonly UiMessage Empty = new("", "");
}
