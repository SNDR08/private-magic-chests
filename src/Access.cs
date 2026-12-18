namespace Ashborne;

[Flags]
public enum Permit { None=0, Open=1, Craft=2, Stack=4, All=7 }
public record Guest(ulong Steam, string Name, Permit Rights);
public record Access(ulong Owner, string Name, string Revision, Guest[] Guests)
{
    public Permit For(ulong user) => user == 0 ? Permit.None :
        user == Owner ? Permit.All : Guests.FirstOrDefault(g=>g.Steam==user)?.Rights ?? Permit.None;
    public bool Can(ulong user, Permit p) => (For(user) & p)==p;
    public static bool MayClaim(ulong user,bool builder,int usedSlots,bool busy,bool confirmed=false) =>
        user!=0 && builder && (usedSlots==0 || (usedSlots>0 && confirmed)) && !busy;
    public static Access Claim(ulong user,string name,bool builder,int usedSlots,bool busy,bool confirmed=false)
    {
        if(!MayClaim(user,builder,usedSlots,busy,confirmed)) throw new InvalidOperationException("Alleen een lege, vrije kist met bouwrechten.");
        return new(user,name,Guid.NewGuid().ToString("N"),[]);
    }
    public Access Change(ulong actor,string expected,ulong target,string name,Permit rights,bool online)
    {
        if(actor==0 || actor!=Owner || expected!=Revision || target==Owner || target==0 ||
            (rights & ~Permit.All)!=0 || (!online && rights!=Permit.None))
            throw new InvalidOperationException("Geen toestemming of de kist is inmiddels gewijzigd.");
        var rows=Guests.Where(g=>g.Steam!=target).ToList();
        if(rights!=Permit.None) rows.Add(new(target,name,rights));
        if(rows.Count>32) throw new InvalidOperationException("Er zijn al 32 gasten. Verwijder eerst iemand.");
        return this with { Revision=Guid.NewGuid().ToString("N"), Guests=rows.ToArray() };
    }
    public bool MayRelease(ulong actor,bool admin,string expected) =>
        actor!=0 && expected==Revision && (Owner==actor || admin);
    public IEnumerable<ulong> Openers => Guests.Where(g=>g.Rights.HasFlag(Permit.Open)).Select(g=>g.Steam).Prepend(Owner);
}

// Only opaque, per-view row numbers go over the wire. The server derives the actor and all Steam IDs.
public record ActionRequest(int Sequence, string Command, string Ticket="", int Row=0, int Value=0);
public record Choice(string Name, Permit Rights, bool Online);
public record StationInfo(int Radius,int Count,bool Auto,string Distance);
public record View(int Sequence, string Message, string Ticket="", string Chest="", string Holder="",
    bool Claim=false, bool Manage=false, bool Release=false, Permit Mine=Permit.None,
    Choice[]? People=null, bool More=false, bool Linked=false,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    StationInfo? Station=null,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    bool WithStations=false,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    bool Filled=false,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    string? CustomName=null, bool Completion=false);
