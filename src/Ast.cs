namespace RazorLight;

// Base node
public abstract record Node;

// Leaf nodes
public record TextNode(string Content) : Node;
public record EscapeNode() : Node;
public record ExpressionNode(string Path) : Node;
public record ModelNode(string TypeName) : Node;

// Block nodes
public record IfNode(Condition Condition, List<Node> Body) : Node
{
    public List<Node>? ElseBody { get; set; }
}

public record ForeachNode(string Variable, string Collection, List<Node> Body) : Node;

// Condition types
public abstract record Condition;
public record TruthyCondition(string Path) : Condition;
public record NotCondition(Condition Inner) : Condition;
public record CompareCondition(string Left, string Op, string Right) : Condition;

// Template root
public record TemplateNode(string? ModelType, List<Node> Body) : Node;

// Internal markers (used during parsing, not in final AST)
internal record IfStartMarker(Condition Condition) : Node;
internal record ElseMarker() : Node;
internal record ElseIfMarker(Condition Condition) : Node;
internal record ForeachStartMarker(string Variable, string Collection) : Node;
internal record EndMarker() : Node;
