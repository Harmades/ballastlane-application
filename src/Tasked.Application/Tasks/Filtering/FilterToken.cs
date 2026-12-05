namespace Tasked.Application.Tasks.Filtering;

internal enum FilterTokenKind
{
    Word,
    String,
    OpenParen,
    CloseParen,
    End,
}

/// <summary>A lexical token. <see cref="Position"/> is the 1-based character position, used in error messages.</summary>
internal readonly record struct FilterToken(FilterTokenKind Kind, string Text, int Position);
