using Xunit;
using RazorLight;

namespace RazorLight.Tests;

public class ParserTests
{
    [Fact]
    public void SimpleTemplate_ParsesCorrectly()
    {
        var result = Parser.Parse("@model MyModel\n\nHello @Name!");
        
        Assert.Equal("MyModel", result.ModelType);
        Assert.Equal(3, result.Body.Count);
        
        Assert.IsType<TextNode>(result.Body[0]);
        Assert.IsType<ExpressionNode>(result.Body[1]);
        Assert.Equal("Name", ((ExpressionNode)result.Body[1]).Path);
        Assert.IsType<TextNode>(result.Body[2]);
    }

    [Fact]
    public void IfBlock_ParsesCorrectly()
    {
        var result = Parser.Parse("@model M\n@(if IsAdmin)\n  Admin\n@(end)");
        
        Assert.Single(result.Body.OfType<IfNode>());
        var ifNode = result.Body.OfType<IfNode>().First();
        Assert.IsType<TruthyCondition>(ifNode.Condition);
        Assert.Equal("IsAdmin", ((TruthyCondition)ifNode.Condition).Path);
    }

    [Fact]
    public void IfElseBlock_ParsesCorrectly()
    {
        var result = Parser.Parse("@model M\n@(if IsAdmin)\n  A\n@(else)\n  B\n@(end)");
        
        var ifNode = result.Body.OfType<IfNode>().First();
        Assert.NotNull(ifNode.ElseBody);
        Assert.NotEmpty(ifNode.ElseBody);
    }

    [Fact]
    public void IfElseIfElse_ParsesCorrectly()
    {
        var result = Parser.Parse(
            "@model M\n@(if A)\n  1\n@(else if B)\n  2\n@(else)\n  3\n@(end)");
        
        var ifNode = result.Body.OfType<IfNode>().First();
        Assert.NotNull(ifNode.ElseBody);
        Assert.Single(ifNode.ElseBody);
        Assert.IsType<IfNode>(ifNode.ElseBody[0]);
    }

    [Fact]
    public void ForeachBlock_ParsesCorrectly()
    {
        var result = Parser.Parse("@model M\n@(foreach item in Items)\n  @item\n@(end)");
        
        var foreachNode = result.Body.OfType<ForeachNode>().First();
        Assert.Equal("item", foreachNode.Variable);
        Assert.Equal("Items", foreachNode.Collection);
    }

    [Fact]
    public void NestedBlocks_ParseCorrectly()
    {
        var result = Parser.Parse(
            "@model M\n@(if A)\n  @(foreach x in X)\n    @x\n  @(end)\n@(end)");
        
        var ifNode = result.Body.OfType<IfNode>().First();
        Assert.Contains(ifNode.Body, n => n is ForeachNode);
    }

    [Fact]
    public void ComparisonCondition_ParsesCorrectly()
    {
        var result = Parser.Parse("@model M\n@(if Count > 5)\n  Many\n@(end)");
        
        var ifNode = result.Body.OfType<IfNode>().First();
        Assert.IsType<CompareCondition>(ifNode.Condition);
        var cond = (CompareCondition)ifNode.Condition;
        Assert.Equal("Count", cond.Left);
        Assert.Equal(">", cond.Op);
        Assert.Equal("5", cond.Right);
    }

    [Fact]
    public void NegationCondition_ParsesCorrectly()
    {
        var result = Parser.Parse("@model M\n@(if !IsDeleted)\n  Show\n@(end)");
        
        var ifNode = result.Body.OfType<IfNode>().First();
        Assert.IsType<NotCondition>(ifNode.Condition);
    }

    [Fact]
    public void UnclosedBlock_ThrowsException()
    {
        Assert.Throws<ParseException>(() => 
            Parser.Parse("@model M\n@(if A)\n  body"));
    }

    [Fact]
    public void UnexpectedEnd_ThrowsException()
    {
        Assert.Throws<ParseException>(() => 
            Parser.Parse("@model M\n@(end)"));
    }

    [Fact]
    public void EscapedAt_ParsesAsEscapeNode()
    {
        var result = Parser.Parse("@model M\n@@");
        
        Assert.Contains(result.Body, n => n is EscapeNode);
    }
}
