using System.Globalization;
namespace Ashborne;

// Protocol 4 carries Dutch prose. Interpret it only on the client. Never translate a player's name or an opaque ID.
internal static class Copy
{
    internal const string Lost="Connection lost. Rejoin the world to check this chest.";
    internal const string Wait="Join a world running Private Magic Chests, then stand near a Magic Chest.";
    internal const string Timeout="The server took too long to respond. Try again near the chest.";
    internal const string Unknown="The chest could not be verified. Check it again before moving items.";
    internal const string StackTail=" Kies 'Dichtstbij' voor de actuele rechten.";
    const string Stacked=" voorwerpen gestapeld.";
    internal static (string Title,string Detail) Header(string? raw)
    {
        var parts=(raw??"").Split('/',StringSplitOptions.TrimEntries);
        if(parts.Length!=3 || !parts[0].StartsWith("Magic Chest",StringComparison.Ordinal)) return ("Magic Chest","");
        var id=parts[0]["Magic Chest".Length..].Trim().TrimStart('#');
        var slots=parts[1].Split(' ')[0];
        var distance=parts[2].Replace(',','.').Split(' ')[0];
        if(!ulong.TryParse(id,out _) || !uint.TryParse(slots,out var n) ||
           !decimal.TryParse(distance,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var meters))
            return ("Magic Chest","");
        return ("Magic Chest  #"+id,FormattableString.Invariant($"{n} slots   ·   {meters:F1} m"));
    }
    internal static string Message(string? text)
    {
        if(string.IsNullOrEmpty(text))return "";
        if(text.StartsWith("HW2 ",StringComparison.Ordinal))return text[4..];
        if(text.EndsWith(StackTail,StringComparison.Ordinal)) text=text[..^StackTail.Length];
        if(text.EndsWith(Stacked,StringComparison.Ordinal) && int.TryParse(text[..^Stacked.Length],out int count) && count>0)
            return count==1?"Added 1 item to an existing stack.":$"Added {count} items to existing stacks.";
        return text switch{
            "De server controleert nog de mod." => "Chest Access is starting up. Try again shortly.",
            "Wacht op de wereldopslag van Kiln." => "Waiting for the world save to load.",
            "Kiln koppelt de opgeslagen rechten aan de kisten." => "Restoring chest permissions. Try again shortly.",
            "De server kan de Magic Chests niet afzonderen. Gebruik ze nog niet voor privéopslag." => "The server cannot isolate Magic Chests. Keep private items out of them.",
            "De inventaris of basis is nog niet bereikbaar." => "The inventory or base is still loading.",
            "De kistbeveiliging is onvolledig. Gebruik geen privéopslag." => "Chest protection is incomplete. Keep private items out of these chests.",
            "De server kan stapelen of craften nog niet per speler regelen." => "Individual crafting or stacking permissions are unavailable. Avoid private storage.",
            "Servercontrole mislukt. Gebruik de kist nog niet voor privéopslag." => "Protection check failed. Keep private items out of this chest.",
            "Wacht tot je karakter en Steam-account geladen zijn." => "Wait for your character and Steam account to load.",
            "Je servergroep geeft geen toegang tot inventarissen." => "Your server role does not allow inventory access.",
            "Actie niet bevestigd. Controleer de kist opnieuw. Zie het serverlogboek." => "The server could not confirm that action. Check the chest again.",
            "Ga binnen je basis naast een Magic Chest staan." => "Stand beside a Magic Chest or station inside your base.",
            "Geen Magic Chest binnen 4 meter. Plaats een magische kist binnen je vlamaltaar." => "Move within 4 m of a Magic Chest or Quick Stack Station at your base.",
            "Je selectie is verlopen. Kies de kist opnieuw." => "Your selection expired. Find the chest again.",
            "Kiln kan deze kist nog niet blijvend herkennen. Probeer het opnieuw." => "This chest is still being registered. Try again shortly.",
            "De inhoud wordt geladen. Probeer het opnieuw." => "The chest is still loading. Try again shortly.",
            "De rechten zijn ondertussen gewijzigd. Haal de actuele rechten op." => "Access changed while you were here. Select the chest again.",
            "Claimen mag alleen bij een lege, vrije kist met bouwrechten." => "You need building rights and an empty public chest.",
            "Deze kist is nu privé." => "This chest is now private.",
            "Alleen de eigenaar kan rechten wijzigen." => "Only the owner can change player access.",
            "Deze speler is vertrokken. Ververs de lijst." => "That player has left. Refresh the player list.",
            "De server heeft de rechten aangepast." => "Player access updated.",
            "Alleen de eigenaar of een beheerder kan deze kist vrijgeven." => "Only the owner or a server admin can make this chest public.",
            "De kist is weer openbaar." => "This chest is now public.",
            "Je mag hier niet stapelen." => "You do not have permission to stack items here.",
            "Er loopt nog een opdracht." => "Another action is in progress. Try again shortly.",
            "Onbekende opdracht. Controleer de versie van Ashborne." => "The server did not recognize that action. Check your Private Magic Chests version.",
            "Maak de kist eerst leeg om hem privé te maken." => "Empty the chest before making it private.",
            "Je hebt bouwrechten nodig om deze kist privé te maken." => "You need building rights to make this chest private.",
            "Geen passende stapels met vrije ruimte." => "No matching stacks have room for more items.",
            "Stapelen mislukt. Controleer de kist." => "Quick Stack failed. Check the chest before trying again.",
            "De server kon het stapelen niet bevestigen." => "Quick Stack was not confirmed. Check the chest before trying again.",
            _=>Unknown
        };
    }
}
