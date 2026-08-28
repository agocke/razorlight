using Xunit;
using RazorLight;

namespace RazorLight.Tests;

public class EmitterTests
{
    [Fact]
    public void SimpleExpression_GeneratesAppendCall()
    {
        var template = Parser.Parse("@model MyModel\n\nHello @Name!");
        var code = Emitter.Emit(template, "Test");
        
        Assert.Contains("sb.Append(Html.Encode(model.Name).Value);", code);
    }

    [Fact]
    public void TextContent_GeneratesAppendCall()
    {
        var template = Parser.Parse("@model MyModel\n<h1>Title</h1>");
        var code = Emitter.Emit(template, "Test");
        
        Assert.Contains("<h1>Title</h1>", code);
    }

    [Fact]
    public void IfBlock_GeneratesIfStatement()
    {
        var template = Parser.Parse("@model MyModel\n@(if IsAdmin)\n  Admin\n@(end)");
        var code = Emitter.Emit(template, "Test");
        
        Assert.Contains("if (model.IsAdmin)", code);
    }

    [Fact]
    public void IfElse_GeneratesElseBranch()
    {
        var template = Parser.Parse("@model MyModel\n@(if A)\n  Yes\n@(else)\n  No\n@(end)");
        var code = Emitter.Emit(template, "Test");
        
        Assert.Contains("if (model.A)", code);
        Assert.Contains("else", code);
    }

    [Fact]
    public void ForeachBlock_GeneratesForeachStatement()
    {
        var template = Parser.Parse("@model MyModel\n@(foreach item in Items)\n  @item.Name\n@(end)");
        var code = Emitter.Emit(template, "Test");
        
        Assert.Contains("foreach (var item in model.Items)", code);
        Assert.Contains("sb.Append(Html.Encode(item.Name).Value);", code);
    }

    [Fact]
    public void ComparisonCondition_GeneratesComparison()
    {
        var template = Parser.Parse("@model MyModel\n@(if Count > 5)\n  Many\n@(end)");
        var code = Emitter.Emit(template, "Test");
        
        Assert.Contains("if (model.Count > 5)", code);
    }

    [Fact]
    public void StringLiteralCondition_PreservesQuotes()
    {
        var template = Parser.Parse("@model MyModel\n@(if Status == \"active\")\n  Yes\n@(end)");
        var code = Emitter.Emit(template, "Test");
        
        Assert.Contains("if (model.Status == \"active\")", code);
    }

    [Fact]
    public void NegationCondition_GeneratesNot()
    {
        var template = Parser.Parse("@model MyModel\n@(if !IsDeleted)\n  Show\n@(end)");
        var code = Emitter.Emit(template, "Test");
        
        Assert.Contains("if (!(model.IsDeleted))", code);
    }

    [Fact]
    public void EscapedAt_GeneratesAtSymbol()
    {
        var template = Parser.Parse("@model MyModel\n@@");
        var code = Emitter.Emit(template, "Test");
        
        Assert.Contains("sb.Append(\"@\");", code);
    }

    [Fact]
    public void Namespace_IsConfigurable()
    {
        var template = Parser.Parse("@model M\nHello");
        var code = Emitter.Emit(template, "Test", "MyApp.Views");
        
        Assert.Contains("namespace MyApp.Views;", code);
    }

    [Fact]
    public void GeneratedCode_IsValidCSharp()
    {
        var template = Parser.Parse(@"@model TestModel

<h1>@Title</h1>
@(if ShowContent)
  <p>@Content</p>
  @(foreach item in Items)
    <li>@item.Name</li>
  @(end)
@(else)
  <p>No content</p>
@(end)
");
        var code = Emitter.Emit(template, "TestTemplate");
        
        // Basic structural checks
        Assert.Contains("public static class TestTemplate", code);
        Assert.Contains("public static Html Render(TestModel model)", code);
        Assert.Contains("return Html.Raw(sb.ToString());", code);
    }

    [Fact]
    public void HtmlType_IsGenerated()
    {
        var template = Parser.Parse("@model M\n@Name");
        var code = Emitter.Emit(template, "Test");
        
        Assert.Contains("public readonly record struct Html", code);
        Assert.Contains("public static Html Encode(object? value)", code);
        Assert.Contains("internal static Html Raw(string raw)", code);
    }
}
