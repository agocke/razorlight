using Xunit;
using RazorLight;

namespace RazorLight.Tests;

public class LexerTests
{
    [Fact]
    public void PlainText_ReturnsTextToken()
    {
        var lexer = new Lexer("Hello World");
        var tokens = lexer.Tokenize().ToList();
        
        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.Text, tokens[0].Type);
        Assert.Equal("Hello World", tokens[0].Value);
        Assert.Equal(TokenType.Eof, tokens[1].Type);
    }

    [Fact]
    public void SimpleExpression_ReturnsExpressionToken()
    {
        var lexer = new Lexer("Hello @Name!");
        var tokens = lexer.Tokenize().ToList();
        
        Assert.Equal(4, tokens.Count);
        Assert.Equal(TokenType.Text, tokens[0].Type);
        Assert.Equal("Hello ", tokens[0].Value);
        Assert.Equal(TokenType.Expression, tokens[1].Type);
        Assert.Equal("Name", tokens[1].Value);
        Assert.Equal(TokenType.Text, tokens[2].Type);
        Assert.Equal("!", tokens[2].Value);
    }

    [Fact]
    public void DottedExpression_ReturnsSingleToken()
    {
        var lexer = new Lexer("@User.Email");
        var tokens = lexer.Tokenize().ToList();
        
        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.Expression, tokens[0].Type);
        Assert.Equal("User.Email", tokens[0].Value);
    }

    [Fact]
    public void TrailingDot_DoesNotIncludeDot()
    {
        var lexer = new Lexer("@Name.");
        var tokens = lexer.Tokenize().ToList();
        
        Assert.Equal(3, tokens.Count);
        Assert.Equal(TokenType.Expression, tokens[0].Type);
        Assert.Equal("Name", tokens[0].Value);
        Assert.Equal(TokenType.Text, tokens[1].Type);
        Assert.Equal(".", tokens[1].Value);
    }

    [Fact]
    public void EscapedAt_ReturnsEscapeToken()
    {
        var lexer = new Lexer("user@@example.com");
        var tokens = lexer.Tokenize().ToList();
        
        Assert.Equal(4, tokens.Count);
        Assert.Equal(TokenType.Text, tokens[0].Type);
        Assert.Equal("user", tokens[0].Value);
        Assert.Equal(TokenType.Escape, tokens[1].Type);
        Assert.Equal("@", tokens[1].Value);
        Assert.Equal(TokenType.Text, tokens[2].Type);
        Assert.Equal("example.com", tokens[2].Value);
    }

    [Fact]
    public void Directive_ReturnsDirectiveStartToken()
    {
        var lexer = new Lexer("@(if IsAdmin)");
        var tokens = lexer.Tokenize().ToList();
        
        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.DirectiveStart, tokens[0].Type);
        Assert.Equal("if IsAdmin", tokens[0].Value);
    }

    [Fact]
    public void DirectiveWithNestedParens_HandlesDepth()
    {
        var lexer = new Lexer("@(foreach item in Items)");
        var tokens = lexer.Tokenize().ToList();
        
        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.DirectiveStart, tokens[0].Type);
        Assert.Equal("foreach item in Items", tokens[0].Value);
    }

    [Fact]
    public void LoneAt_TreatedAsText()
    {
        var lexer = new Lexer("@ not a directive");
        var tokens = lexer.Tokenize().ToList();
        
        Assert.Equal(3, tokens.Count);
        Assert.Equal(TokenType.Text, tokens[0].Type);
        Assert.Equal("@", tokens[0].Value);
    }

    [Fact]
    public void LineAndColumnTracking_Works()
    {
        var lexer = new Lexer("Line1\n@Name");
        var tokens = lexer.Tokenize().ToList();
        
        Assert.Equal(1, tokens[0].Line);
        Assert.Equal(1, tokens[0].Column);
        Assert.Equal(2, tokens[1].Line);
        Assert.Equal(1, tokens[1].Column);
    }
}
