using System;
using System.Collections.Generic;

namespace ProLeak.Core.Requests;

/// <summary>The facts the request checks read: the game layer sets them, and without a game every edit is refused.</summary>
public static class RequestFacts
{
    public static readonly IRequestFacts Off = new Nothing();

    public static IRequestFacts Current { get; set; } = Off;

    private sealed class Nothing : IRequestFacts
    {
        public int LocalPlayer => -1;
        public string? Off => "no game is running";
        public bool UnitExists(int unit) => false;
        public int OwnerOf(int unit) => throw Gone();
        public string TypeOf(int unit) => throw Gone();
        public IReadOnlyList<string> UnitsSold(int unit) => throw Gone();
        public IReadOnlyList<string> UnitsTrained(int unit) => throw Gone();
        public IReadOnlyList<string> ResearchesOffered() => throw Gone();
        public IReadOnlyList<int> OwnUnits() => throw Gone();
        public string CanAffordUnit(int builder, string type) => throw Gone();
        public string CanAffordResearch(string research, int level) => throw Gone();
        public int ResearchLevel(string research) => throw Gone();
        public bool CanSell(int unit) => throw Gone();
        public bool CanDowngrade(int unit) => throw Gone();
        public bool CanTakeSpell(int unit) => throw Gone();
        public IReadOnlyList<string> AbilitiesOf(int unit) => throw Gone();
        public IReadOnlyList<string> SpellChoices() => throw Gone();
        public IReadOnlyList<string> SubSpells(string spell) => throw Gone();
        public IReadOnlyList<string> MastermindChoices() => throw Gone();
        public int LockInPicks() => throw Gone();
        public IReadOnlyList<string> LockInFighters() => throw Gone();
        public IReadOnlyList<int> MegamindExclusions() => throw Gone();
        public IReadOnlyDictionary<string, int> PlaystyleStatuses() => throw Gone();
        public (string Key, IReadOnlyList<string> Args)? HudSignal(string module, string id) => throw Gone();
        public bool OnMap(float x, float z) => throw Gone();
        public IReadOnlyList<int> EmotesOffered() => throw Gone();
        public string EmoteAnimation(int index) => throw Gone();
        public string ChatFiltered(string text) => throw Gone();

        private static InvalidOperationException Gone() => new("no game is running");
    }
}
