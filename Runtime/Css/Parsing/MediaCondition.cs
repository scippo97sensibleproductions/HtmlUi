#nullable enable
namespace HtmlUi.Css;

/// <summary>An @media predicate over a <see cref="MediaEnvironment"/>, evaluated when a stylesheet is applied.</summary>
public sealed class MediaCondition
{
    /// <summary>Queries of this level; any one matching is enough (the comma is an OR).</summary>
    internal MediaQuery[] Queries { get; }

    /// <summary>Enclosing @media condition; all ancestors must also match (nesting is an AND).</summary>
    internal MediaCondition? Parent { get; }

    /// <summary>Builds a condition, optionally nested under a parent condition.</summary>
    internal MediaCondition(MediaQuery[] queries, MediaCondition? parent = null)
    {
        Queries = queries;
        Parent = parent;
    }

    /// <summary>Tests the condition against the size of the page and the wishes of the player.</summary>
    public bool Matches(in MediaEnvironment environment)
    {
        if (Parent != null && !Parent.Matches(environment)) return false;
        if (Queries == null || Queries.Length == 0) return false;
        for (int i = 0; i < Queries.Length; i++)
            if (Queries[i].Matches(environment)) return true;
        return false;
    }
}
