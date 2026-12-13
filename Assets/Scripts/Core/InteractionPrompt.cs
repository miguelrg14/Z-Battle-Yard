using System;

namespace ZBattleYard.Core
{
    /// <summary>
    /// What the interaction prompt shows while the player looks at something: a title, then a price or a short text,
    /// then the interact key unless <see cref="ShowKey"/> is off (nothing to press for).
    /// The price stays a number so the UI turns it into text only when the prompt changes, not every frame.
    /// </summary>
    public readonly struct InteractionPrompt : IEquatable<InteractionPrompt>
    {
        public const int NoPrice = -1;

        public readonly string Title;
        public readonly string Detail;
        public readonly int Price;
        public readonly bool ShowKey;

        InteractionPrompt(string title, string detail, int price, bool showKey)
        {
            Title = title ?? "";
            Detail = detail ?? "";
            Price = price;
            ShowKey = showKey;
        }

        public bool HasPrice => Price >= 0;

        public static InteractionPrompt WithPrice(string title, int price) =>
            new InteractionPrompt(title, null, Math.Max(0, price), true);

        public static InteractionPrompt WithText(string title, string detail, bool showKey = true) =>
            new InteractionPrompt(title, detail, NoPrice, showKey);

        public bool Equals(InteractionPrompt other) =>
            Price == other.Price && ShowKey == other.ShowKey &&
            string.Equals(Title, other.Title, StringComparison.Ordinal) &&
            string.Equals(Detail, other.Detail, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is InteractionPrompt other && Equals(other);
        public override int GetHashCode() => ((Title?.GetHashCode() ?? 0) * 397) ^ Price;
        public override string ToString() => HasPrice ? $"{Title}: {Price}" : $"{Title}: {Detail}";
    }
}
