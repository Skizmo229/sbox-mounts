namespace Source1.Mcv;

/// <summary>Things of one kind, such as hats. The chosen one is that whose <see cref="Choice{T}.Item"/> equals what there is now.</summary>
/// <param name="Group">The heading that the category is under.</param>
/// <param name="IsOnHead">Whether these things are best seen from near.</param>
internal sealed record ChoiceCategory<T>( string Title, string Group, bool IsOnHead, Choice<T>[] Choices );

/// <param name="Item">Everything as it would be with this choice, such as the whole look with another hat.</param>
/// <param name="Group">The heading that the choice is under, if any.</param>
internal readonly record struct Choice<T>( string Title, T Item, string Group = null );
