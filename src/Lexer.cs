namespace RazorLight;

public class Lexer
{
    private readonly string _source;
    private int _pos;
    private int _line = 1;
    private int _column = 1;

    public Lexer(string source)
    {
        _source = source;
    }

    public IEnumerable<Token> Tokenize()
    {
        while (!IsEof)
        {
            var token = NextToken();
            if (token != null)
                yield return token;
        }
        yield return new Token(TokenType.Eof, "", _line, _column);
    }

    private Token? NextToken()
    {
        if (IsEof) return null;

        var startLine = _line;
        var startCol = _column;

        // Escape: @@
        if (LookingAt("@@"))
        {
            Advance(2);
            return new Token(TokenType.Escape, "@", startLine, startCol);
        }

        // Directive: @(...)
        if (LookingAt("@("))
        {
            Advance(2);
            var content = ScanDirectiveContent();
            return new Token(TokenType.DirectiveStart, content, startLine, startCol);
        }

        // Model directive: @model TypeName (special case - no parens needed)
        if (LookingAt("@model ") || LookingAt("@model\t"))
        {
            Advance(7); // skip "@model "
            var typeName = ScanToEndOfLine();
            return new Token(TokenType.DirectiveStart, "model " + typeName, startLine, startCol);
        }

        // Expression: @identifier
        if (LookingAt("@") && !IsEofAt(1) && IsIdentStart(Peek(1)))
        {
            Advance(1);
            var ident = ScanIdentifier();
            return new Token(TokenType.Expression, ident, startLine, startCol);
        }

        // Text: everything until next @
        var text = ScanText();
        if (text.Length > 0)
            return new Token(TokenType.Text, text, startLine, startCol);

        // Lone @ that doesn't match anything — treat as text
        if (Current == '@')
        {
            Advance(1);
            return new Token(TokenType.Text, "@", startLine, startCol);
        }

        return null;
    }

    private string ScanText()
    {
        var start = _pos;
        while (!IsEof && Current != '@')
        {
            Advance(1);
        }
        return _source[start.._pos];
    }

    private string ScanToEndOfLine()
    {
        var start = _pos;
        while (!IsEof && Current != '\n' && Current != '\r')
        {
            Advance(1);
        }
        return _source[start.._pos].Trim();
    }

    private string ScanIdentifier()
    {
        var start = _pos;
        
        while (!IsEof && (IsIdentChar(Current) || Current == '.'))
        {
            // Don't include trailing dot
            if (Current == '.' && (IsEofAt(1) || !IsIdentStart(Peek(1))))
                break;
            Advance(1);
        }
        
        return _source[start.._pos];
    }

    private string ScanDirectiveContent()
    {
        var start = _pos;
        var depth = 1;

        while (!IsEof && depth > 0)
        {
            if (Current == '(')
                depth++;
            else if (Current == ')')
                depth--;

            if (depth > 0)
                Advance(1);
        }

        var content = _source[start.._pos];
        
        if (!IsEof && Current == ')')
            Advance(1); // consume closing )

        return content;
    }

    private bool LookingAt(string s)
    {
        if (_pos + s.Length > _source.Length)
            return false;
        return _source.AsSpan(_pos, s.Length).SequenceEqual(s);
    }

    private void Advance(int count)
    {
        for (int i = 0; i < count && !IsEof; i++)
        {
            if (Current == '\n')
            {
                _line++;
                _column = 1;
            }
            else
            {
                _column++;
            }
            _pos++;
        }
    }

    private char Current => _source[_pos];
    private char Peek(int offset) => _source[_pos + offset];
    private bool IsEof => _pos >= _source.Length;
    private bool IsEofAt(int offset) => _pos + offset >= _source.Length;
    
    private static bool IsIdentStart(char c) => char.IsLetter(c) || c == '_';
    private static bool IsIdentChar(char c) => char.IsLetterOrDigit(c) || c == '_';
}
