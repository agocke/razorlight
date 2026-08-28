namespace RazorLight;

public enum TokenType
{
    Text,           // Raw text content
    Escape,         // @@ → literal @
    Expression,     // @Name, @User.Email
    DirectiveStart, // @( with content
    Eof
}

public record Token(TokenType Type, string Value, int Line, int Column)
{
    public override string ToString() => $"{Type}({Value}) at {Line}:{Column}";
}
