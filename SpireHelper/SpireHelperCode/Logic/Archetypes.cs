using System.Text.Json;
using System.Text.Json.Serialization;

namespace SpireHelper.SpireHelperCode.Logic;

public class PriorityRule
{
    [JsonPropertyName("min")] public int Min { get; set; }
    [JsonPropertyName("cards")] public List<string> Cards { get; set; } = new();
}

public class Archetype
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    /// <summary>Card id (ModelId.Entry) to role: "core" or "support".</summary>
    [JsonPropertyName("cards")] public Dictionary<string, string> Cards { get; set; } = new();
    [JsonPropertyName("priority")] public List<PriorityRule> Priority { get; set; } = new();
    [JsonPropertyName("relics")] public List<string> Relics { get; set; } = new();
}

public class ArchetypeData
{
    [JsonPropertyName("characters")] public Dictionary<string, List<Archetype>> Characters { get; set; } = new();

    public static ArchetypeData Parse(string json) =>
        JsonSerializer.Deserialize<ArchetypeData>(json) ?? throw new JsonException("empty archetypes file");
}

public enum RecColor { Gold, Cream, Muted }

/// <summary>Stars: 2 = priority, 1 = fits the build, 0 = no star.</summary>
public record Recommendation(int Stars, string Text, RecColor Color, string Name)
{
    /// <summary>Stars and the build name only, for grids where the full text would cover the cards.</summary>
    public string Short => Stars > 0 ? $"{new string('★', Stars)} {Name}" : Name;
}

/// <summary>Build path of one deck for one character, and the hint for a card or relic against it.</summary>
public class Archetypes
{
    private const int PathThreshold = 4;

    private readonly Tr _tr;
    private readonly string _character;
    private readonly IReadOnlyList<Archetype> _list;
    private readonly int[] _count; // deck cards in each archetype's `cards` (priority-only cards do not count)
    private readonly Archetype? _path;
    private readonly int _pathIndex = -1;
    private readonly Dictionary<string, int> _inDeck;

    public Archetypes(ArchetypeData data, string character, IEnumerable<string> deck, Tr tr)
    {
        _tr = tr;
        _character = character;
        _list = data.Characters.GetValueOrDefault(character) ?? new List<Archetype>();
        var cards = deck.ToList();
        _inDeck = cards.GroupBy(c => c).ToDictionary(g => g.Key, g => g.Count());
        _count = new int[_list.Count];
        var score = new int[_list.Count];
        for (int i = 0; i < _list.Count; i++)
            foreach (var card in cards)
                if (_list[i].Cards.TryGetValue(card, out var role))
                {
                    _count[i]++;
                    score[i] += role == "core" ? 2 : 1;
                }
        int best = score.Length == 0 ? 0 : score.Max();
        if (best >= PathThreshold && score.Count(s => s == best) == 1)
        {
            _pathIndex = Array.IndexOf(score, best);
            _path = _list[_pathIndex];
        }
    }

    public Archetype? Path => _path;

    /// <summary>Copies of this card id already in the deck.</summary>
    public int InDeck(string card) => _inDeck.GetValueOrDefault(card);

    /// <summary>Display name: key SPIREHELPER.arch.&lt;CHARACTER&gt;.&lt;archetype id&gt; (names are not stored in archetypes.json).</summary>
    public string NameOf(Archetype a) => _tr($"SPIREHELPER.arch.{_character}.{a.Id}");

    public Recommendation? Recommend(string card)
    {
        // Priority: a rule fired by the deck lists this card. The archetype with most deck cards wins.
        int priority = -1;
        for (int i = 0; i < _list.Count; i++)
            if (_list[i].Priority.Any(r => _count[i] >= r.Min && r.Cards.Contains(card)) && (priority < 0 || _count[i] > _count[priority]))
                priority = i;
        if (priority >= 0) return new Recommendation(2, _tr.F("SPIREHELPER.ui.rec_priority", ("name", NameOf(_list[priority]))), RecColor.Gold, NameOf(_list[priority]));

        if (_path != null && _path.Cards.ContainsKey(card))
            return new Recommendation(1, _tr.F("SPIREHELPER.ui.rec_path", ("name", NameOf(_path)), ("n", _count[_pathIndex])), RecColor.Gold, NameOf(_path));

        int other = -1;
        for (int i = 0; i < _list.Count; i++)
            if (_list[i].Cards.ContainsKey(card) && (other < 0 || _count[i] > _count[other])) other = i;
        if (other < 0) return null;
        return _path == null
            ? new Recommendation(0, _count[other] > 0 ? _tr.F("SPIREHELPER.ui.rec_other", ("name", NameOf(_list[other])), ("n", _count[other])) : NameOf(_list[other]), RecColor.Cream, NameOf(_list[other]))
            : new Recommendation(0, _tr.F("SPIREHELPER.ui.rec_off_path", ("name", NameOf(_list[other]))), RecColor.Muted, NameOf(_list[other]));
    }

    /// <summary>
    /// Up to <paramref name="max"/> cards to upgrade, best first: priority cards of the build, then core, then support.
    /// The build is the deck's path, or without one the archetype with most deck cards. Cards outside it are skipped.
    /// </summary>
    public IReadOnlyList<string> UpgradePicks(IEnumerable<string> upgradable, int max = 3)
    {
        int target = _pathIndex;
        if (target < 0 && _count.Length > 0 && _count.Max() > 0) target = Array.IndexOf(_count, _count.Max());
        if (target < 0) return Array.Empty<string>();
        var a = _list[target];
        int Rank(string c) => a.Priority.Any(r => r.Cards.Contains(c)) ? 0 : a.Cards[c] == "core" ? 1 : 2;
        return upgradable.Distinct().Where(a.Cards.ContainsKey).OrderBy(Rank).Take(max).ToList();
    }

    public Recommendation? RecommendRelic(string relic) =>
        _path != null && _path.Relics.Contains(relic)
            ? new Recommendation(1, _tr.F("SPIREHELPER.ui.rec_relic", ("name", NameOf(_path))), RecColor.Gold, NameOf(_path))
            : null;
}
