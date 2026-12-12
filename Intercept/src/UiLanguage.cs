namespace CadDustLab;

public enum UiLanguage { Russian, English }

internal static class GameText
{
    internal static string Pick(this UiLanguage language, string russian, string english) =>
        language == UiLanguage.Russian ? russian : english;

    internal static string BotName(this UiLanguage language, bool east, int id) =>
        $"{Side(language, east)} {id:00}";

    internal static string Side(this UiLanguage language, bool east) =>
        language.Faction(east).ToUpperInvariant();

    internal static string Faction(this UiLanguage language,bool east)=>east
        ? language.Pick("Коллектив","Collective") : language.Pick("Доминион","Dominion");

    internal static string AdviserName(this UiLanguage language,bool east)=>east
        ? language.Pick("Адъютант XV 08","Adjutant XV 08") : language.Pick("Мира","Mira");
}

internal readonly record struct UiMessage(string Russian, string English)
{
    internal string In(UiLanguage language) => language.Pick(Russian, English);
    internal static readonly UiMessage Empty = new("", "");
}
