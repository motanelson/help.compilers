
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace CSharpToNASM
{
    // =========================================================
    // TOKEN
    // =========================================================

    class Token
    {
        public string Type;
        public string Value;

        public Token(string type, string value)
        {
            Type = type;
            Value = value;
        }
    }

    // =========================================================
    // LEXER
    // =========================================================

    class Lexer
    {
        private string input;
        private int pos;

        public Lexer(string source)
        {
            input = source;
            pos = 0;
        }

        public List<Token> Tokenize()
        {
            List<Token> tokens = new List<Token>();

            while (pos < input.Length)
            {
                char ch = input[pos];

                if (char.IsWhiteSpace(ch))
                {
                    pos++;
                    continue;
                }

                // Line comments
                if (ch == '/' && pos + 1 < input.Length &&
                    input[pos + 1] == '/')
                {
                    pos += 2;

                    while (pos < input.Length &&
                           input[pos] != '\n')
                        pos++;

                    continue;
                }

                // String literals
                if (ch == '"')
                {
                    pos++;
                    StringBuilder str = new StringBuilder();

                    while (pos < input.Length &&
                           input[pos] != '"')
                    {
                        if (input[pos] == '\\')
                        {
                            pos++;

                            if (pos >= input.Length)
                                throw new Exception("Invalid string escape.");

                            char esc = input[pos++];

                            switch (esc)
                            {
                                case 'n': str.Append('\n'); break;
                                case 't': str.Append('\t'); break;
                                case 'r': str.Append('\r'); break;
                                case '"': str.Append('"'); break;
                                case '\\': str.Append('\\'); break;
                                default: str.Append(esc); break;
                            }
                        }
                        else
                        {
                            str.Append(input[pos++]);
                        }
                    }

                    if (pos >= input.Length)
                        throw new Exception("Unterminated string.");

                    pos++;

                    tokens.Add(new Token("STRING", str.ToString()));
                    continue;
                }

                // Numbers
                if (char.IsDigit(ch))
                {
                    StringBuilder num = new StringBuilder();

                    while (pos < input.Length &&
                           char.IsDigit(input[pos]))
                    {
                        num.Append(input[pos++]);
                    }

                    tokens.Add(new Token("NUMBER", num.ToString()));
                    continue;
                }

                // Identifiers
                if (char.IsLetter(ch) || ch == '_')
                {
                    StringBuilder id = new StringBuilder();

                    while (pos < input.Length &&
                           (char.IsLetterOrDigit(input[pos]) ||
                            input[pos] == '_'))
                    {
                        id.Append(input[pos++]);
                    }

                    tokens.Add(new Token("IDENT", id.ToString()));
                    continue;
                }

                // Two-character operators
                if (pos + 1 < input.Length)
                {
                    string two = input.Substring(pos, 2);

                    if (two == "==" || two == "!=" ||
                        two == "<=" || two == ">=")
                    {
                        tokens.Add(new Token("OP", two));
                        pos += 2;
                        continue;
                    }
                }

                // Single-character operators and punctuation
                if ("+-*/%=<>{}(),;.".IndexOf(ch) >= 0)
                {
                    tokens.Add(new Token("PUNCT", ch.ToString()));
                    pos++;
                    continue;
                }

                throw new Exception(
                    "Unexpected character '" + ch +
                    "' at position " + pos);
            }

            tokens.Add(new Token("EOF", ""));
            return tokens;
        }
    }

    // =========================================================
    // ABSTRACT SYNTAX TREE
    // =========================================================

    abstract class Expr { }

    class LiteralExpr : Expr
    {
        public string Value;
        public string Kind;

        public LiteralExpr(string value, string kind)
        {
            Value = value;
            Kind = kind;
        }
    }

    class VariableExpr : Expr
    {
        public string Name;

        public VariableExpr(string name)
        {
            Name = name;
        }
    }

    class BinaryExpr : Expr
    {
        public string Op;
        public Expr Left;
        public Expr Right;

        public BinaryExpr(string op, Expr left, Expr right)
        {
            Op = op;
            Left = left;
            Right = right;
        }
    }

    abstract class Stmt { }

    class VarDeclStmt : Stmt
    {
        public string Name;
        public Expr Init;

        public VarDeclStmt(string name, Expr init)
        {
            Name = name;
            Init = init;
        }
    }

    class AssignStmt : Stmt
    {
        public string Name;
        public Expr Value;

        public AssignStmt(string name, Expr value)
        {
            Name = name;
            Value = value;
        }
    }

    class PrintStmt : Stmt
    {
        public string Method;
        public Expr Arg;

        public PrintStmt(string method, Expr arg)
        {
            Method = method;
            Arg = arg;
        }
    }

    class BlockStmt : Stmt
    {
        public List<Stmt> Statements;

        public BlockStmt(List<Stmt> statements)
        {
            Statements = statements;
        }
    }

    class IfStmt : Stmt
    {
        public Expr Condition;
        public Stmt ThenBranch;
        public Stmt ElseBranch;

        public IfStmt(Expr condition, Stmt thenBranch,
                      Stmt elseBranch)
        {
            Condition = condition;
            ThenBranch = thenBranch;
            ElseBranch = elseBranch;
        }
    }

    class WhileStmt : Stmt
    {
        public Expr Condition;
        public Stmt Body;

        public WhileStmt(Expr condition, Stmt body)
        {
            Condition = condition;
            Body = body;
        }
    }

    // =========================================================
    // PARSER
    // =========================================================

    class Parser
    {
        private List<Token> tokens;
        private int current;

        public Parser(List<Token> input)
        {
            tokens = input;
            current = 0;
        }

        private Token Peek()
        {
            return tokens[current];
        }

        private Token Consume()
        {
            return tokens[current++];
        }

        private bool Match(string type, string value)
        {
            if (Peek().Type == type && Peek().Value == value)
            {
                Consume();
                return true;
            }

            return false;
        }

        private Token Expect(string type, string value = null)
        {
            Token t = Peek();

            if (t.Type == type &&
                (value == null || t.Value == value))
            {
                return Consume();
            }

            throw new Exception(
                "Parse error: expected " + type +
                " '" + value + "', found " +
                t.Type + " '" + t.Value + "'");
        }

        public List<Stmt> ParseProgram()
        {
            List<Stmt> statements = new List<Stmt>();

            // Skip using directives
            while (Match("IDENT", "using"))
            {
                while (Peek().Type != "EOF" &&
                       !(Peek().Type == "PUNCT" &&
                         Peek().Value == ";"))
                {
                    Consume();
                }

                Expect("PUNCT", ";");
            }

            // Handle class and Main() wrapper
            if (Match("IDENT", "class"))
            {
                Expect("IDENT");
                Expect("PUNCT", "{");

                // Find Main method
                bool foundMain = false;

                while (Peek().Type != "EOF")
                {
                    if (Match("IDENT", "Main"))
                    {
                        foundMain = true;
                        break;
                    }

                    Consume();
                }

                if (!foundMain)
                    throw new Exception("Main method not found.");

                Expect("PUNCT", "(");

                while (!(Peek().Type == "PUNCT" &&
                         Peek().Value == ")"))
                {
                    if (Peek().Type == "EOF")
                        throw new Exception("Invalid Main method.");

                    Consume();
                }

                Expect("PUNCT", ")");
                Expect("PUNCT", "{");

                while (!(Peek().Type == "PUNCT" &&
                         Peek().Value == "}"))
                {
                    if (Peek().Type == "EOF")
                        throw new Exception("Unexpected end of Main.");

                    statements.Add(ParseStatement());
                }

                Expect("PUNCT", "}");
                Expect("PUNCT", "}");
            }
            else
            {
                // Top-level statements
                while (Peek().Type != "EOF")
                    statements.Add(ParseStatement());
            }

            return statements;
        }

        private Stmt ParseStatement()
        {
            Token t = Peek();

            // Variable declaration
            if (t.Type == "IDENT" && t.Value == "int")
            {
                Consume();

                string name = Expect("IDENT").Value;
                Expr init = null;

                if (Match("PUNCT", "="))
                    init = ParseExpression();

                Expect("PUNCT", ";");

                return new VarDeclStmt(name, init);
            }

            // While loop
            if (t.Type == "IDENT" && t.Value == "while")
            {
                Consume();

                Expect("PUNCT", "(");
                Expr condition = ParseExpression();
                Expect("PUNCT", ")");

                Stmt body = ParseBlockOrStatement();

                return new WhileStmt(condition, body);
            }

            // If statement
            if (t.Type == "IDENT" && t.Value == "if")
            {
                Consume();

                Expect("PUNCT", "(");
                Expr condition = ParseExpression();
                Expect("PUNCT", ")");

                Stmt thenBranch = ParseBlockOrStatement();
                Stmt elseBranch = null;

                if (Match("IDENT", "else"))
                    elseBranch = ParseBlockOrStatement();

                return new IfStmt(
                    condition, thenBranch, elseBranch);
            }

            // Console.Write / Console.WriteLine
            if (t.Type == "IDENT" && t.Value == "Console")
            {
                Consume();

                Expect("PUNCT", ".");

                string method = Expect("IDENT").Value;

                if (method != "Write" &&
                    method != "WriteLine")
                {
                    throw new Exception(
                        "Unsupported Console method: " + method);
                }

                Expect("PUNCT", "(");
                Expr arg = ParseExpression();
                Expect("PUNCT", ")");
                Expect("PUNCT", ";");

                return new PrintStmt(method, arg);
            }

            // Assignment
            if (t.Type == "IDENT")
            {
                string name = Consume().Value;

                Expect("PUNCT", "=");

                Expr value = ParseExpression();

                Expect("PUNCT", ";");

                return new AssignStmt(name, value);
            }

            throw new Exception(
                "Unexpected statement: " + t.Value);
        }

        private Stmt ParseBlockOrStatement()
        {
            if (Match("PUNCT", "{"))
            {
                List<Stmt> statements = new List<Stmt>();

                while (!Match("PUNCT", "}"))
                {
                    if (Peek().Type == "EOF")
                        throw new Exception("Unclosed block.");

                    statements.Add(ParseStatement());
                }

                return new BlockStmt(statements);
            }

            return ParseStatement();
        }

        // Expression precedence

        private Expr ParseExpression()
        {
            return ParseRelational();
        }

        private Expr ParseRelational()
        {
            Expr left = ParseAdditive();

            while (Peek().Value == "==" ||
                   Peek().Value == "!=" ||
                   Peek().Value == "<" ||
                   Peek().Value == "<=" ||
                   Peek().Value == ">" ||
                   Peek().Value == ">=")
            {
                string op = Consume().Value;
                Expr right = ParseAdditive();

                left = new BinaryExpr(op, left, right);
            }

            return left;
        }

        private Expr ParseAdditive()
        {
            Expr left = ParseMultiplicative();

            while (Peek().Value == "+" ||
                   Peek().Value == "-")
            {
                string op = Consume().Value;
                Expr right = ParseMultiplicative();

                left = new BinaryExpr(op, left, right);
            }

            return left;
        }

        private Expr ParseMultiplicative()
        {
            Expr left = ParsePrimary();

            while (Peek().Value == "*" ||
                   Peek().Value == "/" ||
                   Peek().Value == "%")
            {
                string op = Consume().Value;
                Expr right = ParsePrimary();

                left = new BinaryExpr(op, left, right);
            }

            return left;
        }

        private Expr ParsePrimary()
        {
            Token t = Peek();

            if (t.Type == "NUMBER")
            {
                Consume();
                return new LiteralExpr(t.Value, "int");
            }

            if (t.Type == "STRING")
            {
                Consume();
                return new LiteralExpr(t.Value, "string");
            }

            if (t.Type == "IDENT")
            {
                Consume();
                return new VariableExpr(t.Value);
            }

            if (Match("PUNCT", "("))
            {
                Expr exp = ParseExpression();
                Expect("PUNCT", ")");
                return exp;
            }

            throw new Exception(
                "Unexpected expression token: " + t.Value);
        }
    }

    // =========================================================
    // NASM CODE GENERATOR
    // =========================================================

    class NASMCompiler
    {
        private List<string> instructions =
            new List<string>();

        private List<string> data =
            new List<string>();

        private Dictionary<string, int> locals =
            new Dictionary<string, int>();

        private int localOffset = 0;
        private int labelCount = 0;
        private int stringCount = 0;

        private string GetLabel(string prefix)
        {
            return prefix + "_" + (labelCount++);
        }

        private string AddString(string value)
        {
            string id = "str_" + (stringCount++);

            byte[] bytes = Encoding.UTF8.GetBytes(value);

            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < bytes.Length; i++)
            {
                if (i > 0)
                    sb.Append(", ");

                sb.Append(bytes[i]);
            }

            if (bytes.Length == 0)
                sb.Append("0");

            data.Add("    " + id + ": db " + sb);
            data.Add("    " + id + "_len equ $ - " + id);

            return id;
        }

        public string Compile(List<Stmt> statements)
        {
            instructions.Clear();
            data.Clear();
            locals.Clear();

            localOffset = 0;
            labelCount = 0;
            stringCount = 0;

            instructions.Add("; ------------------------------------------");
            instructions.Add("; Mini C# to NASM Compiler");
            instructions.Add("; Target: Linux x86-64 ELF64");
            instructions.Add("; ------------------------------------------");
            instructions.Add("");
            instructions.Add("default rel");
            instructions.Add("");
            instructions.Add("section .text");
            instructions.Add("global _start");
            instructions.Add("");
            instructions.Add("_start:");
            instructions.Add("    push rbp");
            instructions.Add("    mov rbp, rsp");
            instructions.Add("    sub rsp, 256");
            instructions.Add("");

            foreach (Stmt stmt in statements)
                CompileStatement(stmt);

            instructions.Add("");
            instructions.Add("    ; Exit program");
            instructions.Add("    mov rax, 60");
            instructions.Add("    xor rdi, rdi");
            instructions.Add("    syscall");

            EmitRuntimeRoutines();

            // Build output file
            StringBuilder output = new StringBuilder();

            output.AppendLine("; Generated NASM Assembly");

            output.AppendLine();
            output.AppendLine("section .rodata");

            foreach (string item in data)
                output.AppendLine(item);

            output.AppendLine("    nl_char: db 10");

            output.AppendLine();
            output.AppendLine("section .bss");
            output.AppendLine("    itoa_buffer: resb 32");

            output.AppendLine();

            foreach (string line in instructions)
                output.AppendLine(line);

            return output.ToString();
        }

        // -----------------------------------------------------
        // Compile statements
        // -----------------------------------------------------

        private void CompileStatement(Stmt node)
        {
            if (node is VarDeclStmt)
            {
                VarDeclStmt v = (VarDeclStmt)node;

                localOffset += 8;

                if (localOffset > 256)
                    throw new Exception("Too many local variables.");

                locals[v.Name] = localOffset;

                if (v.Init != null)
                {
                    CompileExpr(v.Init);

                    instructions.Add(
                        "    mov [rbp - " + localOffset +
                        "], rax ; int " + v.Name);
                }
            }

            else if (node is AssignStmt)
            {
                AssignStmt a = (AssignStmt)node;

                int offset;

                if (!locals.TryGetValue(a.Name, out offset))
                    throw new Exception(
                        "Undeclared variable: " + a.Name);

                CompileExpr(a.Value);

                instructions.Add(
                    "    mov [rbp - " + offset +
                    "], rax ; " + a.Name);
            }

            else if (node is BlockStmt)
            {
                BlockStmt b = (BlockStmt)node;

                foreach (Stmt s in b.Statements)
                    CompileStatement(s);
            }

            else if (node is IfStmt)
            {
                IfStmt i = (IfStmt)node;

                string elseLabel = GetLabel("else");
                string endLabel = GetLabel("endif");

                CompileExpr(i.Condition);

                instructions.Add("    cmp rax, 0");

                instructions.Add(
                    "    je " +
                    (i.ElseBranch != null ?
                     elseLabel : endLabel));

                CompileStatement(i.ThenBranch);

                if (i.ElseBranch != null)
                {
                    instructions.Add("    jmp " + endLabel);
                    instructions.Add(elseLabel + ":");

                    CompileStatement(i.ElseBranch);
                }

                instructions.Add(endLabel + ":");
            }

            else if (node is WhileStmt)
            {
                WhileStmt w = (WhileStmt)node;

                string startLabel = GetLabel("while_start");
                string endLabel = GetLabel("while_end");

                instructions.Add(startLabel + ":");

                CompileExpr(w.Condition);

                instructions.Add("    cmp rax, 0");
                instructions.Add("    je " + endLabel);

                CompileStatement(w.Body);

                instructions.Add("    jmp " + startLabel);
                instructions.Add(endLabel + ":");
            }

            else if (node is PrintStmt)
            {
                PrintStmt p = (PrintStmt)node;

                if (p.Arg is LiteralExpr &&
                    ((LiteralExpr)p.Arg).Kind == "string")
                {
                    string strId =
                        AddString(((LiteralExpr)p.Arg).Value);

                    instructions.Add(
                        "    lea rsi, [rel " + strId + "]");

                    instructions.Add(
                        "    mov rdx, " + strId + "_len");

                    instructions.Add(
                        "    call sys_print_string");
                }
                else
                {
                    CompileExpr(p.Arg);

                    instructions.Add(
                        "    call sys_print_int");
                }

                if (p.Method == "WriteLine")
                    instructions.Add("    call sys_print_newline");
            }
        }

        // -----------------------------------------------------
        // Compile expressions
        // -----------------------------------------------------

        private void CompileExpr(Expr node)
        {
            if (node is LiteralExpr)
            {
                LiteralExpr l = (LiteralExpr)node;

                if (l.Kind == "int")
                {
                    instructions.Add(
                        "    mov rax, " + l.Value);
                }
                else
                {
                    throw new Exception(
                        "String not supported in numeric expressions.");
                }
            }

            else if (node is VariableExpr)
            {
                VariableExpr v = (VariableExpr)node;

                int offset;

                if (!locals.TryGetValue(v.Name, out offset))
                    throw new Exception(
                        "Unknown variable: " + v.Name);

                instructions.Add(
                    "    mov rax, [rbp - " + offset +
                    "] ; read " + v.Name);
            }

            else if (node is BinaryExpr)
            {
                BinaryExpr b = (BinaryExpr)node;

                CompileExpr(b.Right);

                instructions.Add("    push rax");

                CompileExpr(b.Left);

                instructions.Add("    pop rbx");

                switch (b.Op)
                {
                    case "+":
                        instructions.Add("    add rax, rbx");
                        break;

                    case "-":
                        instructions.Add("    sub rax, rbx");
                        break;

                    case "*":
                        instructions.Add("    imul rax, rbx");
                        break;

                    case "/":
                        instructions.Add("    cqo");
                        instructions.Add("    idiv rbx");
                        break;

                    case "%":
                        instructions.Add("    cqo");
                        instructions.Add("    idiv rbx");
                        instructions.Add("    mov rax, rdx");
                        break;

                    case "==":
                        instructions.Add("    cmp rax, rbx");
                        instructions.Add("    sete al");
                        instructions.Add("    movzx rax, al");
                        break;

                    case "!=":
                        instructions.Add("    cmp rax, rbx");
                        instructions.Add("    setne al");
                        instructions.Add("    movzx rax, al");
                        break;

                    case "<":
                        instructions.Add("    cmp rax, rbx");
                        instructions.Add("    setl al");
                        instructions.Add("    movzx rax, al");
                        break;

                    case "<=":
                        instructions.Add("    cmp rax, rbx");
                        instructions.Add("    setle al");
                        instructions.Add("    movzx rax, al");
                        break;

                    case ">":
                        instructions.Add("    cmp rax, rbx");
                        instructions.Add("    setg al");
                        instructions.Add("    movzx rax, al");
                        break;

                    case ">=":
                        instructions.Add("    cmp rax, rbx");
                        instructions.Add("    setge al");
                        instructions.Add("    movzx rax, al");
                        break;

                    default:
                        throw new Exception(
                            "Unsupported operator: " + b.Op);
                }
            }
        }

        // -----------------------------------------------------
        // Linux system call runtime
        // -----------------------------------------------------

        private void EmitRuntimeRoutines()
        {
            instructions.Add("");

            instructions.Add("; Runtime functions");
            instructions.Add("");

            instructions.Add("sys_print_string:");
            instructions.Add("    mov rax, 1");
            instructions.Add("    mov rdi, 1");
            instructions.Add("    syscall");
            instructions.Add("    ret");

            instructions.Add("");

            instructions.Add("sys_print_newline:");
            instructions.Add("    mov rax, 1");
            instructions.Add("    mov rdi, 1");
            instructions.Add("    lea rsi, [rel nl_char]");
            instructions.Add("    mov rdx, 1");
            instructions.Add("    syscall");
            instructions.Add("    ret");

            instructions.Add("");

            instructions.Add("sys_print_int:");
            instructions.Add("    push rbp");
            instructions.Add("    mov rbp, rsp");
            instructions.Add("    lea rdi, [rel itoa_buffer + 31]");
            instructions.Add("    mov byte [rdi], 0");
            instructions.Add("    mov rbx, 10");
            instructions.Add("    mov r8, rax");
            instructions.Add("    test rax, rax");
            instructions.Add("    jns .positive");
            instructions.Add("    neg rax");

            instructions.Add(".positive:");
            instructions.Add(".convert:");
            instructions.Add("    xor rdx, rdx");
            instructions.Add("    div rbx");
            instructions.Add("    add dl, '0'");
            instructions.Add("    dec rdi");
            instructions.Add("    mov [rdi], dl");
            instructions.Add("    test rax, rax");
            instructions.Add("    jnz .convert");

            instructions.Add("    test r8, r8");
            instructions.Add("    jns .print");
            instructions.Add("    dec rdi");
            instructions.Add("    mov byte [rdi], '-'");

            instructions.Add(".print:");
            instructions.Add("    mov rsi, rdi");
            instructions.Add("    lea rdx, [rel itoa_buffer + 31]");
            instructions.Add("    sub rdx, rdi");
            instructions.Add("    mov rax, 1");
            instructions.Add("    mov rdi, 1");
            instructions.Add("    syscall");
            instructions.Add("    leave");
            instructions.Add("    ret");
        }
    }

    // =========================================================
    // MAIN PROGRAM
    // =========================================================

    class Program
    {
        static int Main(string[] args)
        {
            Console.BackgroundColor= ConsoleColor.White;
            Console.ForegroundColor= ConsoleColor.Black;
            Console.Clear();
            Console.OutputEncoding = Encoding.UTF8;

            // Check command line arguments
            if (args.Length != 2)
            {
                Console.WriteLine(
                    "CSharpToNASM - C# to NASM Compiler");

                Console.WriteLine();

                Console.WriteLine(
                    "Usage: CSharpToNASM input.cs output.asm");

                Console.WriteLine();

                Console.WriteLine(
                    "Example: CSharpToNASM program.cs program.asm");

                return 1;
            }

            string inputFile = args[0];
            string outputFile = args[1];

            try
            {
                if (!File.Exists(inputFile))
                    throw new Exception(
                        "Input file not found: " + inputFile);

                Console.WriteLine("C# to NASM Compiler");
                Console.WriteLine("-----------------------------");

                Console.WriteLine("Input:  " + inputFile);
                Console.WriteLine("Output: " + outputFile);

                // Read source file
                string source = File.ReadAllText(
                    inputFile, Encoding.UTF8);

                Console.WriteLine();
                Console.WriteLine("[1] Lexical analysis...");

                Lexer lexer = new Lexer(source);
                List<Token> tokens = lexer.Tokenize();

                Console.WriteLine(
                    "    Tokens: " + tokens.Count);

                Console.WriteLine("[2] Syntax analysis...");

                Parser parser = new Parser(tokens);
                List<Stmt> ast = parser.ParseProgram();

                Console.WriteLine(
                    "    Statements: " + ast.Count);

                Console.WriteLine("[3] Generating NASM...");

                NASMCompiler compiler = new NASMCompiler();
                string assembly = compiler.Compile(ast);

                // Write output file
                File.WriteAllText(
                    outputFile,
                    assembly,
                    new UTF8Encoding(false));

                Console.WriteLine();
                Console.WriteLine(
                    "Compilation successful!");

                Console.WriteLine(
                    "NASM file generated: " + outputFile);

                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine("COMPILATION ERROR:");
                Console.WriteLine(ex.Message);

                return 1;
            }
        }
    }
}
