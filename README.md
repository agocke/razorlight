# RazorLight

A compile-time template engine for C#. Write `.rlt` templates, get type-safe C# code.

## Quick Example

**`Templates/Welcome.rlt`**
```html
@model WelcomeModel

<h1>Hello @Name</h1>
@(if IsAdmin)
  <p>Admin panel access granted</p>
@(end)
<ul>
@(foreach item in Items)
  <li>@item.Title</li>
@(end)
</ul>
```

**Usage:**
```csharp
var html = Welcome.Render(new WelcomeModel 
{ 
    Name = "Alice", 
    IsAdmin = true, 
    Items = products 
});
```

## Features

- **Compile-time type checking** — `@User.Naem` fails at build time
- **Simple syntax** — `@Name` for expressions, `@(if)/@(end)` for control flow
- **Fast** — compiles to StringBuilder calls, no runtime parsing
- **Safe** — automatic HTML encoding
- **AOT compatible** — no reflection

## Installation

```xml
<ItemGroup>
  <PackageReference Include="RazorLight" Version="1.0.0" />
  <AdditionalFiles Include="Templates\**\*.rlt" />
</ItemGroup>
```

## Syntax Reference

| Syntax | Description |
|--------|-------------|
| `@model Type` | Declare model type |
| `@Name` | Output property value (HTML encoded) |
| `@Item.Prop` | Dotted property access |
| `@@` | Literal `@` |
| `@(if cond)` | Start conditional |
| `@(else if cond)` | Else-if branch |
| `@(else)` | Else branch |
| `@(foreach x in y)` | Start loop |
| `@(end)` | End block |

See [docs/SYNTAX.md](docs/SYNTAX.md) for full reference.

## How It Works

RazorLight uses a C# source generator to compile templates at build time:

```
Templates/Welcome.rlt  →  source generator  →  Welcome.g.cs  →  compiler  →  assembly
```

The generated code is plain C# with no runtime dependencies:

```csharp
public static class Welcome
{
    public static string Render(WelcomeModel model)
    {
        var sb = new StringBuilder();
        sb.Append("<h1>Hello ");
        sb.Append(HtmlEncode(model.Name));
        // ...
        return sb.ToString();
    }
}
```

## Design Principles

1. **Templates are dumb** — complex logic belongs in C#, not templates
2. **Fail fast** — catch errors at compile time, not runtime
3. **Simple grammar** — LL(1) parseable, no ambiguity
4. **No magic** — generated code is readable and debuggable

## CLI Tool

RazorLight also provides a command-line tool for compiling templates outside of MSBuild:

```bash
# Install
dotnet tool install -g RazorLight.Cli

# Compile templates
razorlight compile Templates/ -o Generated/

# Watch mode
razorlight watch Templates/ -o Generated/

# Validate without generating
razorlight check Templates/
```

See [docs/CLI.md](docs/CLI.md) for full CLI reference.

## Documentation

- [Syntax Reference](docs/SYNTAX.md)
- [CLI Reference](docs/CLI.md)
- [Design Document](docs/DESIGN.md)

## License

MIT
