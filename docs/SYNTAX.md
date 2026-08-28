# RazorLight Syntax Reference

## Model Declaration

Every template should declare its model type:

```html
@model MyNamespace.MyModel
```

This determines the type of the `model` parameter in the generated `Render` method.

## Expressions

### Simple Identifiers

```html
@Name
@Title
@Count
```

Outputs the property value from the model, HTML encoded.

### Dotted Paths

```html
@User.Email
@Order.Customer.Name
@Item.Price
```

Accesses nested properties.

### Inside Loops

```html
@(foreach item in Items)
  @item.Name      <!-- loop variable -->
  @Title          <!-- model property -->
@(end)
```

Loop variables take precedence. Model properties remain accessible by name.

## Escaping

### Literal `@`

Use `@@` to output a literal `@`:

```html
Email: user@@example.com
```

Outputs: `Email: user@example.com`

### HTML Encoding

All expressions are automatically HTML encoded:

```html
@Content
```

If `Content` is `<script>alert('xss')</script>`, outputs:

```html
&lt;script&gt;alert(&#x27;xss&#x27;)&lt;/script&gt;
```

## Control Flow

### If Statements

```html
@(if IsLoggedIn)
  <p>Welcome back!</p>
@(end)
```

### If-Else

```html
@(if IsAdmin)
  <p>Admin Panel</p>
@(else)
  <p>Access Denied</p>
@(end)
```

### If-Else If-Else

```html
@(if Role == "admin")
  <p>Admin</p>
@(else if Role == "moderator")
  <p>Moderator</p>
@(else)
  <p>User</p>
@(end)
```

### Conditions

Supported condition forms:

```html
@(if IsActive)                 <!-- truthy check -->
@(if !IsDeleted)               <!-- negation -->
@(if Count > 0)                <!-- comparison -->
@(if Status == "active")       <!-- equality -->
@(if Price >= 100)             <!-- greater/less than or equal -->
@(if Name != null)             <!-- null check -->
```

**Operators:** `==`, `!=`, `>`, `<`, `>=`, `<=`, `!`

**Literals:** numbers, `"strings"`, `true`, `false`, `null`

**Not supported:** `&&`, `||`, arithmetic. Use nested `@(if)` or compute in C#.

## Loops

### Foreach

```html
@(foreach item in Items)
  <li>@item.Name - $@item.Price</li>
@(end)
```

### Nested Loops

```html
@(foreach category in Categories)
  <h2>@category.Name</h2>
  @(foreach product in category.Products)
    <p>@product.Name</p>
  @(end)
@(end)
```

### Loop Variable Scope

The loop variable is only available inside the loop:

```html
@(foreach x in Items)
  @x.Name    <!-- OK -->
@(end)
@x.Name      <!-- Error: x not defined -->
```

## Text and Whitespace

Everything not starting with `@` is literal text:

```html
<div class="container">
  <p>Hello, World!</p>
</div>
```

Whitespace is preserved exactly as written.

## Complete Example

```html
@model PageModel

<!DOCTYPE html>
<html>
<head>
  <title>@Title</title>
</head>
<body>
  <header>
    <h1>@Heading</h1>
    @(if User != null)
      <p>Welcome, @User.Name!</p>
    @(else)
      <p>Please <a href="/login">log in</a>.</p>
    @(end)
  </header>

  <main>
    @(if Items.Count > 0)
      <ul>
      @(foreach item in Items)
        <li>
          @item.Name
          @(if item.IsNew)
            <span class="badge">NEW</span>
          @(end)
        </li>
      @(end)
      </ul>
    @(else)
      <p>No items found.</p>
    @(end)
  </main>

  <footer>
    <p>&copy; @Year @Company</p>
  </footer>
</body>
</html>
```

## Grammar

For the formal grammar specification, see [DESIGN.md](DESIGN.md#grammar-ll1).
