using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Translates the kernel (static C# over arrays) to JavaScript. It knows only what the kernel uses and
// stops with an error on anything else, so a construct it might get wrong never slips through.
// Usage: kernel2js OUT.js FILE.cs...
var trees = args.Skip(1).Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), path: f)).ToArray();
var comp = CSharpCompilation.Create("k", trees, new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) }, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
var errors = comp.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
if (errors.Count > 0) { errors.ForEach(e => Console.Error.WriteLine(e)); return 1; }
var js = new StringBuilder("// Generated from unity/Assets/HouseBuilder/Core by tools/kernel2js. Do not edit: change the C# and run web/build.sh.\n");
js.Append("const copy = (s, so, d, dst, n) => { d.set(s.subarray(so, so + n), dst); };\n");
foreach (var t in trees)
{
    var tr = new Translator(comp.GetSemanticModel(t));
    foreach (var c in t.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>()) js.Append(tr.Class(c));
}
File.WriteAllText(args[0], js.ToString());
return 0;

class Translator
{
    readonly SemanticModel m;
    public Translator(SemanticModel model) { m = model; }
    static Exception No(SyntaxNode n) { var p = n.GetLocation().GetLineSpan(); return new NotSupportedException($"{Path.GetFileName(p.Path)}:{p.StartLinePosition.Line + 1}: {n.Kind()} is not supported: {n}"); }
    SpecialType Ty(ExpressionSyntax e) => m.GetTypeInfo(e).Type?.SpecialType ?? SpecialType.None;
    static bool Whole(SpecialType t) => t is SpecialType.System_Int32 or SpecialType.System_Byte;

    public string Class(ClassDeclarationSyntax c)
    {
        if (!c.Modifiers.Any(SyntaxKind.StaticKeyword)) throw No(c);
        var s = new StringBuilder($"\nexport const {c.Identifier.Text} = {{\n");
        foreach (var x in c.Members)
        {
            if (x is FieldDeclarationSyntax f)
            {
                if (!f.Modifiers.Any(SyntaxKind.ConstKeyword)) throw No(f);
                foreach (var v in f.Declaration.Variables) s.Append($"  {v.Identifier.Text}: {Literal(((IFieldSymbol)m.GetDeclaredSymbol(v)).ConstantValue, v)},\n");
            }
            else if (x is MethodDeclarationSyntax d)
            {
                if (d.ParameterList.Parameters.Any(p => p.Modifiers.Count > 0 || p.Default != null) || d.ExpressionBody != null) throw No(d);
                s.Append($"  {d.Identifier.Text}({string.Join(", ", d.ParameterList.Parameters.Select(p => p.Identifier.Text))}) {Block(d.Body, "  ")},\n");
            }
            else throw No(x);
        }
        return s.Append("};\n").ToString();
    }

    static string Literal(object v, SyntaxNode n) => v switch
    {
        null => "null",
        bool b => b ? "true" : "false",
        int i => i.ToString(CultureInfo.InvariantCulture),
        byte i => i.ToString(CultureInfo.InvariantCulture),
        double d => d.ToString("R", CultureInfo.InvariantCulture),
        string t => System.Text.Json.JsonSerializer.Serialize(t),
        _ => throw No(n)
    };

    string Block(BlockSyntax b, string ind) => "{\n" + string.Concat(b.Statements.Select(x => ind + "  " + Stmt(x, ind + "  ") + "\n")) + ind + "}";

    string Vars(VariableDeclarationSyntax d) => "let " + string.Join(", ", d.Variables.Select(v => v.Identifier.Text + (v.Initializer == null ? "" : " = " + Expr(v.Initializer.Value))));

    string Stmt(StatementSyntax s, string ind)
    {
        switch (s)
        {
            case BlockSyntax b: return Block(b, ind);
            case LocalDeclarationStatementSyntax l: return Vars(l.Declaration) + ";";
            case ExpressionStatementSyntax e: return Expr(e.Expression) + ";";
            case ReturnStatementSyntax r: return r.Expression == null ? "return;" : "return " + Expr(r.Expression) + ";";
            case BreakStatementSyntax: return "break;";
            case ContinueStatementSyntax: return "continue;";
            case IfStatementSyntax i: return $"if ({Expr(i.Condition)}) {Stmt(i.Statement, ind)}" + (i.Else == null ? "" : $"\n{ind}else {Stmt(i.Else.Statement, ind)}");
            case WhileStatementSyntax w: return $"while ({Expr(w.Condition)}) {Stmt(w.Statement, ind)}";
            case EmptyStatementSyntax: return ";";
            case ForStatementSyntax f:
                return $"for ({(f.Declaration != null ? Vars(f.Declaration) : string.Join(", ", f.Initializers.Select(Expr)))}; {(f.Condition == null ? "" : Expr(f.Condition))}; {string.Join(", ", f.Incrementors.Select(Expr))}) {Stmt(f.Statement, ind)}";
            case SwitchStatementSyntax w:
                return $"switch ({Expr(w.Expression)}) {{\n" + string.Concat(w.Sections.Select(x => string.Concat(x.Labels.Select(l => l is CaseSwitchLabelSyntax c ? $"{ind}  case {Expr(c.Value)}:\n" : l is DefaultSwitchLabelSyntax ? $"{ind}  default:\n" : throw No(l))) + string.Concat(x.Statements.Select(y => $"{ind}    {Stmt(y, ind + "    ")}\n")))) + ind + "}";
            default: throw No(s);
        }
    }

    string Expr(ExpressionSyntax e)
    {
        var k = m.GetConstantValue(e);
        if (k.HasValue) return Literal(k.Value, e) is var t && t.StartsWith('-') ? $"({t})" : t;
        switch (e)
        {
            case ParenthesizedExpressionSyntax p: return "(" + Expr(p.Expression) + ")";
            case IdentifierNameSyntax id: return id.Identifier.Text;
            case ElementAccessExpressionSyntax a when a.ArgumentList.Arguments.Count == 1: return $"{Expr(a.Expression)}[{Expr(a.ArgumentList.Arguments[0].Expression)}]";
            case ConditionalExpressionSyntax c: return $"({Expr(c.Condition)} ? {Expr(c.WhenTrue)} : {Expr(c.WhenFalse)})";
            case PrefixUnaryExpressionSyntax u when u.IsKind(SyntaxKind.LogicalNotExpression): return "!" + Expr(u.Operand);
            case PrefixUnaryExpressionSyntax u when u.IsKind(SyntaxKind.UnaryMinusExpression): return Whole(Ty(u)) ? $"(-{Expr(u.Operand)} | 0)" : $"(-{Expr(u.Operand)})";
            case PostfixUnaryExpressionSyntax u when u.Parent is ExpressionStatementSyntax or ForStatementSyntax && u.Operand is IdentifierNameSyntax && Whole(Ty(u.Operand)): return Expr(u.Operand) + (u.IsKind(SyntaxKind.PostIncrementExpression) ? "++" : "--");
            case CastExpressionSyntax c: return Cast(c);
            case BinaryExpressionSyntax b: return Binary(b.OperatorToken.Text, b.Left, b.Right, Ty(b), b);
            case AssignmentExpressionSyntax a: return Assign(a);
            case MemberAccessExpressionSyntax x when x.Name.Identifier.Text == "Length": return Expr(x.Expression) + ".length";
            case ArrayCreationExpressionSyntax n when n.Initializer == null && n.Type.RankSpecifiers.Count == 1:
                return $"new {(n.Type.ElementType.ToString() switch { "int" => "Int32Array", "byte" => "Uint8Array", "double" => "Float64Array", _ => throw No(n) })}({Expr(n.Type.RankSpecifiers[0].Sizes[0])})";
            case InvocationExpressionSyntax i: return Call(i);
            default: throw No(e);
        }
    }

    string Cast(CastExpressionSyntax c)
    {
        var from = Ty(c.Expression); var to = Ty(c); var x = Expr(c.Expression);
        if (to == SpecialType.System_Double) return x;
        if (to == SpecialType.System_Byte && Whole(from)) return $"({x} & 255)";
        if (to == SpecialType.System_Int32 && from == SpecialType.System_Double) return $"(Math.trunc({x}) | 0)";
        if (to == SpecialType.System_Int32 && from == SpecialType.System_Char) return $"{x}.charCodeAt(0)";
        if (to == SpecialType.System_Int32 && Whole(from)) return x;
        throw No(c);
    }

    string Binary(string op, ExpressionSyntax l, ExpressionSyntax r, SpecialType t, SyntaxNode at)
    {
        string a = Expr(l), b = Expr(r);
        switch (op)
        {
            case "&&": case "||": case "<": case ">": case "<=": case ">=": return $"({a} {op} {b})";
            case "==": case "!=": return $"({a} {op}= {b})";
        }
        if (t == SpecialType.System_String && op == "+") { foreach (var s in new[] { l, r }) if (Ty(s) is not (SpecialType.System_String or SpecialType.System_Char)) throw No(at); return $"({a} + {b})"; }
        if (t == SpecialType.System_Double && op is "+" or "-" or "*" or "/" && t == SpecialType.System_Double) return $"({a} {op} {b})";
        if (t == SpecialType.System_Boolean && op is "|" or "&" && t == SpecialType.System_Boolean) throw No(at);
        if (Whole(t)) switch (op)
        {
            case "*": return $"Math.imul({a}, {b})";
            case "+": case "-": case "/": case "%": case "&": case "|": case "<<": case ">>": return op is "&" or "|" or "<<" or ">>" ? $"({a} {op} {b})" : $"({a} {op} {b} | 0)";
        }
        throw No(at);
    }

    string Assign(AssignmentExpressionSyntax a)
    {
        var op = a.OperatorToken.Text; var l = Expr(a.Left);
        if (op == "=") return $"{l} = {Expr(a.Right)}";
        if (a.Left is not IdentifierNameSyntax && !(a.Left is ElementAccessExpressionSyntax && !a.Left.DescendantNodes().Any(n => n is InvocationExpressionSyntax or AssignmentExpressionSyntax or PostfixUnaryExpressionSyntax))) throw No(a); // the target is worked out twice, so it must have no side effects
        return $"{l} = {Binary(op[..^1], a.Left, a.Right, Ty(a.Left), a)}";
    }

    string Call(InvocationExpressionSyntax i)
    {
        var s = (IMethodSymbol)m.GetSymbolInfo(i).Symbol ?? throw No(i);
        var a = string.Join(", ", i.ArgumentList.Arguments.Select(x => Expr(x.Expression)));
        var type = s.ContainingType.ToString();
        if (SymbolEqualityComparer.Default.Equals(s.ContainingAssembly, m.Compilation.Assembly)) return $"{s.ContainingType.Name}.{s.Name}({a})";
        if (type == "System.Math") return s.Name switch { "Sqrt" => "Math.sqrt", "Floor" => "Math.floor", "Ceiling" => "Math.ceil", "Abs" => "Math.abs", "Min" => "Math.min", "Max" => "Math.max", _ => throw No(i) } + $"({a})";
        if (type == "System.Array" && s.Name == "Copy" && i.ArgumentList.Arguments.Count == 5) return $"copy({a})";
        throw No(i);
    }
}
