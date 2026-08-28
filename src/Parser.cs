using System.Text.RegularExpressions;

namespace RazorLight;

public class Parser
{
    private readonly List<Token> _tokens;
    private int _pos;

    public Parser(IEnumerable<Token> tokens)
    {
        _tokens = tokens.ToList();
    }

    public static TemplateNode Parse(string source)
    {
        var lexer = new Lexer(source);
        var parser = new Parser(lexer.Tokenize());
        return parser.ParseTemplate();
    }

    public TemplateNode ParseTemplate()
    {
        string? modelType = null;
        var body = new List<Node>();
        var stack = new Stack<(string Type, List<Node> Body, object? Data)>();
        stack.Push(("root", body, null));

        while (Current.Type != TokenType.Eof)
        {
            var node = ParseSegment();
            
            switch (node)
            {
                case ModelNode m:
                    modelType = m.TypeName;
                    break;
                    
                case IfStartMarker ifStart:
                    var ifNode = new IfNode(ifStart.Condition, new List<Node>());
                    stack.Peek().Body.Add(ifNode);
                    stack.Push(("if", ifNode.Body, ifNode));
                    break;
                    
                case ElseIfMarker elseIf:
                    if (stack.Peek().Type is not "if" and not "elseif")
                        throw new ParseException("Unexpected @(else if) outside of @(if)", Current);
                    
                    var prevForElseIf = stack.Pop();
                    var parentIf = (IfNode)prevForElseIf.Data!;
                    var elseIfNode = new IfNode(elseIf.Condition, new List<Node>());
                    parentIf.ElseBody = new List<Node> { elseIfNode };
                    stack.Push(("elseif", elseIfNode.Body, elseIfNode));
                    break;
                    
                case ElseMarker:
                    if (stack.Peek().Type is not "if" and not "elseif")
                        throw new ParseException("Unexpected @(else) outside of @(if)", Current);
                    
                    var prevForElse = stack.Pop();
                    var ifForElse = (IfNode)prevForElse.Data!;
                    ifForElse.ElseBody = new List<Node>();
                    stack.Push(("else", ifForElse.ElseBody, ifForElse));
                    break;
                    
                case ForeachStartMarker foreachStart:
                    var foreachNode = new ForeachNode(foreachStart.Variable, foreachStart.Collection, new List<Node>());
                    stack.Peek().Body.Add(foreachNode);
                    stack.Push(("foreach", foreachNode.Body, foreachNode));
                    break;
                    
                case EndMarker:
                    if (stack.Count <= 1)
                        throw new ParseException("Unexpected @(end) with no open block", Current);
                    stack.Pop();
                    break;
                    
                default:
                    stack.Peek().Body.Add(node);
                    break;
            }
        }

        if (stack.Count > 1)
        {
            var unclosed = stack.Peek().Type;
            throw new ParseException($"Unclosed @({unclosed}) block at end of template", Current);
        }

        return new TemplateNode(modelType, body);
    }

    private Node ParseSegment()
    {
        var token = Current;
        Advance();

        return token.Type switch
        {
            TokenType.Text => new TextNode(token.Value),
            TokenType.Escape => new EscapeNode(),
            TokenType.Expression => new ExpressionNode(token.Value),
            TokenType.DirectiveStart => ParseDirective(token),
            _ => throw new ParseException($"Unexpected token: {token.Type}", token)
        };
    }

    private Node ParseDirective(Token token)
    {
        var content = token.Value.Trim();
        
        if (content.StartsWith("model "))
            return new ModelNode(content[6..].Trim());
            
        if (content == "end")
            return new EndMarker();
            
        if (content == "else")
            return new ElseMarker();
            
        if (content.StartsWith("else if "))
            return new ElseIfMarker(ParseCondition(content[8..]));
            
        if (content.StartsWith("if "))
            return new IfStartMarker(ParseCondition(content[3..]));
            
        if (content.StartsWith("foreach "))
            return ParseForeachDirective(content[8..]);
            
        throw new ParseException($"Unknown directive: {content}", token);
    }

    private ForeachStartMarker ParseForeachDirective(string content)
    {
        // Expected: "variable in collection"
        var match = Regex.Match(content.Trim(), @"^(\w+)\s+in\s+(\w+(?:\.\w+)*)$");
        if (!match.Success)
            throw new ParseException($"Invalid foreach syntax: {content}. Expected: foreach variable in collection", Current);
            
        return new ForeachStartMarker(match.Groups[1].Value, match.Groups[2].Value);
    }

    private Condition ParseCondition(string text)
    {
        text = text.Trim();
        
        // Negation: !expr
        if (text.StartsWith("!"))
            return new NotCondition(ParseCondition(text[1..].TrimStart()));
        
        // Comparison: a == b, a > b, etc.
        var match = Regex.Match(text, @"^(\w+(?:\.\w+)*)\s*(==|!=|>=|<=|>|<)\s*(.+)$");
        if (match.Success)
            return new CompareCondition(
                match.Groups[1].Value,
                match.Groups[2].Value,
                match.Groups[3].Value.Trim()
            );
        
        // Simple truthy: identifier
        if (Regex.IsMatch(text, @"^\w+(?:\.\w+)*$"))
            return new TruthyCondition(text);
            
        throw new ParseException($"Invalid condition: {text}", Current);
    }

    private Token Current => _pos < _tokens.Count ? _tokens[_pos] : _tokens[^1];
    private void Advance() => _pos++;
}

public class ParseException : Exception
{
    public Token? Token { get; }
    public int Line => Token?.Line ?? 0;
    public int Column => Token?.Column ?? 0;
    
    public ParseException(string message, Token? token = null) 
        : base(token != null ? $"{message} at line {token.Line}, column {token.Column}" : message)
    {
        Token = token;
    }
}
